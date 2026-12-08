//using Dapper;
//using Microsoft.Data.SqlClient;
//using Microsoft.EntityFrameworkCore;
//using NexgenCosysReport.DbContext;
//using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
//using NexgenCosysReport.Inteface.ServiceInterface.Common;
//using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
//using System.Data;

//namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
//{
//    public class DepositUnverifiedRepository : IDepositUnverified
//    {
//        private readonly AppDbContext _context;
//        private readonly IDateConverterService _dateConverter;
//        private readonly ILogger<DepositUnverifiedRepository> _logger;

//        public DepositUnverifiedRepository(
//            AppDbContext context,
//            IDateConverterService dateConverter,
//            ILogger<DepositUnverifiedRepository> logger)
//        {
//            _context = context;
//            _dateConverter = dateConverter;
//            _logger = logger;

//            // Map SP output columns that don't exactly match the DTO property names.
//            // Dapper only matches by exact (case-insensitive) name, so without this,
//            // "Collector" and "AccountOpenOnBs" from the SPs never bind.
//            if (SqlMapper.GetTypeMap(typeof(DepositUnverifiedRowDto)) is not CustomPropertyTypeMap)
//            {
//                SqlMapper.SetTypeMap(
//                    typeof(DepositUnverifiedRowDto),
//                    new CustomPropertyTypeMap(typeof(DepositUnverifiedRowDto), (type, columnName) =>
//                    {
//                        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
//                        {
//                            ["Collector"] = nameof(DepositUnverifiedRowDto.CollectorName),
//                            ["AccountOpenOnBs"] = nameof(DepositUnverifiedRowDto.AccountOpenDate),
//                        };
//                        var propName = map.TryGetValue(columnName, out var mapped) ? mapped : columnName;
//                        return type.GetProperty(propName)!;
//                    })
//                );
//            }
//        }

//        public async Task<DepositUnverifiedData> GetDepositUnverified(DepositUnverifiedRequest request)
//        {
//            var connectionString = _context.Database.GetConnectionString();
//            using var connection = new SqlConnection(connectionString);
//            await connection.OpenAsync();

//            string spName = GetStoredProcedureName(request.ReportType);

//            // --- Date parameters ---
//            // The "A" and "U" SPs concatenate @SqlFilterExpFrom / @SqlSqlFilterExpTo directly
//            // into dynamic SQL as a date literal, e.g.:
//            //     DV.VerifiedDateOn >= ' + @SqlFilterExpFrom + '
//            // so the *value itself* must already contain the surrounding quotes, e.g. '2025-01-15'.
//            // Sending an unquoted "08/01/2025" turns it into arithmetic (08 / 01 / 2025) and
//            // silently kills the correlated subquery matches for VerifiedDate/Till/By.
//            string fromDateSql = "'1900-01-01'";
//            string toDateSql = "'2099-12-31'";

//            if (!string.IsNullOrEmpty(request.FromDate) && request.FromDate != "-1")
//            {
//                var fromDateAd = await _dateConverter.NepaliToEnglishAsync(request.FromDate);
//                fromDateSql = $"'{fromDateAd:yyyy-MM-dd}'";
//            }

//            if (!string.IsNullOrEmpty(request.ToDate) && request.ToDate != "-1")
//            {
//                var toDateAd = await _dateConverter.NepaliToEnglishAsync(request.ToDate);
//                toDateSql = $"'{toDateAd:yyyy-MM-dd}'";
//            }

//            // Member ID filter (if provided)
//            long memberId = -1;
//            if (!string.IsNullOrEmpty(request.MemberId))
//            {
//                var memberSql = "SELECT MemMemberRegistrationId FROM MemMemberRegistration WHERE MemberId = @MemberId";
//                var result = await connection.QueryFirstOrDefaultAsync<long?>(memberSql, new { MemberId = request.MemberId });
//                if (result.HasValue)
//                    memberId = result.Value;
//            }

//            // Branch filter
//            string branchFilter = "-1";
//            if (!string.IsNullOrEmpty(request.BranchIds) && request.BranchIds != "-1")
//            {
//                branchFilter = request.BranchIds;
//            }

//            // sp_5_43_GetDepositStatementVerification uses different table aliases
//            // (a / m) than the other two SPs (MA / MR), and has no HurCollector join at all.
//            bool isVerificationOnlySp = request.ReportType == "V";

//            string filterExpression = BuildFilterExpression(
//                memberId, branchFilter, request.DepositTypeId, request.CollectorId, isVerificationOnlySp);

//            // sorted in memory by ReportSorter
//            string orderByClause = string.Empty;

//            var parameters = new DynamicParameters();
//            parameters.Add("@SqlFilterExp", filterExpression);
//            parameters.Add("@SqlFilterExpOrder", orderByClause);

//            // sp_5_43_GetDepositStatementVerification only declares 2 parameters.
//            // Sending the date params to it throws a SQL exception.
//            if (!isVerificationOnlySp)
//            {
//                parameters.Add("@SqlFilterExpFrom", fromDateSql);
//                parameters.Add("@SqlSqlFilterExpTo", toDateSql);
//            }

//            _logger.LogInformation(
//                "SP: {SpName}, Filter: {Filter}, OrderBy: {OrderBy}, From: {From}, To: {To}",
//                spName, filterExpression, orderByClause, fromDateSql, toDateSql);

//            var rows = (await connection.QueryAsync<DepositUnverifiedRowDto>(
//                spName,
//                parameters,
//                commandType: CommandType.StoredProcedure
//            )).AsList();

//            // sp_5_43_GetDepositStatementUnVerifiedReport never returns VerifiedDate at all
//            // (unverified rows have none by definition), and none of the SPs return a
//            // dedicated IsVerified bit column — derive it instead of trusting a bound value.
//            foreach (var row in rows)
//            {
//                row.IsVerified = !string.IsNullOrWhiteSpace(row.VerifiedDate);
//            }

//            return new DepositUnverifiedData
//            {
//                Rows = rows,
//                TotalRecords = rows.Count,
//                VerifiedCount = rows.Count(r => r.IsVerified),
//                UnverifiedCount = rows.Count(r => !r.IsVerified)
//            };
//        }

//        private string BuildFilterExpression(
//            long memberId, string branchFilter, string? depositTypeId, string? collectorId, bool isVerificationOnlySp)
//        {
//            var filters = new List<string>();

//            // sp_5_43_GetDepositStatementVerification aliases MemMemberRegistration as "m"
//            // and MamAccountOpening as "a" — not "MR"/"MA" like the other two SPs.
//            string memberAlias = isVerificationOnlySp ? "m" : "MR";
//            string officeAlias = isVerificationOnlySp ? "a" : "MA";

//            if (memberId != -1)
//                filters.Add($" And {memberAlias}.MemMemberRegistrationId = {memberId}");

//            if (branchFilter != "-1")
//                filters.Add($" And {officeAlias}.UsmOfficeId in ({branchFilter})");

//            if (!string.IsNullOrEmpty(depositTypeId) && depositTypeId != "-1")
//                filters.Add($" And {officeAlias}.SycDepositTypeId = {depositTypeId}");

//            // sp_5_43_GetDepositStatementVerification doesn't join HurCollector at all,
//            // so a collector filter has no valid column to bind to there — skip it.
//            if (!isVerificationOnlySp && !string.IsNullOrEmpty(collectorId) && collectorId != "-1")
//                filters.Add($" And {officeAlias}.HurCollectorId = {collectorId}");

//            return string.Join(" ", filters);
//        }

//        private string GetStoredProcedureName(string reportType)
//        {
//            return reportType switch
//            {
//                "V" => "sp_5_43_GetDepositStatementVerification",
//                "U" => "sp_5_43_GetDepositStatementUnVerifiedReport",
//                _ => "sp_5_43_GetAllDepositStatementVerifiedUnVerifiedReport"  // A = All
//            };
//        }


//    }
//}



using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    public class DepositUnverifiedRepository : IDepositUnverified
    {
        private const string NoFilter = "-1";
        private const int CommandTimeoutSeconds = 180;

        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<DepositUnverifiedRepository> _logger;

        public DepositUnverifiedRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<DepositUnverifiedRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;

            // SP columns that don't match the DTO property names
            if (SqlMapper.GetTypeMap(typeof(DepositUnverifiedRowDto)) is not CustomPropertyTypeMap)
            {
                SqlMapper.SetTypeMap(
                    typeof(DepositUnverifiedRowDto),
                    new CustomPropertyTypeMap(typeof(DepositUnverifiedRowDto), (type, columnName) =>
                    {
                        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["Collector"] = nameof(DepositUnverifiedRowDto.CollectorName),
                            ["AccountOpenOnBs"] = nameof(DepositUnverifiedRowDto.AccountOpenDate),
                            ["OpenedDate"] = nameof(DepositUnverifiedRowDto.AccountOpenDate),
                            ["ContactNo"] = nameof(DepositUnverifiedRowDto.Contact),
                            ["PhoneNo"] = nameof(DepositUnverifiedRowDto.Contact),
                            ["PermanentAddress"] = nameof(DepositUnverifiedRowDto.Address),
                            ["VerifiedOnTime"] = nameof(DepositUnverifiedRowDto.VerifiedTime),
                        };
                        var propName = map.TryGetValue(columnName, out var mapped) ? mapped : columnName;
                        return type.GetProperty(propName)!;
                    }));
            }
        }

        public async Task<DepositUnverifiedData> GetDepositUnverified(DepositUnverifiedRequest request)
        {
            using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync();

            var reportType = (request.ReportType ?? "A").Trim().ToUpperInvariant();
            bool isVerifiedSp = reportType == "V";
            bool memberMode = !string.IsNullOrWhiteSpace(request.MemberId);

            long memberRegistrationId = -1;
            if (memberMode)
            {
                var found = await connection.QueryFirstOrDefaultAsync<long?>(
                    "SELECT MemMemberRegistrationId FROM MemMemberRegistration WHERE MemberId = @MemberId",
                    new { MemberId = request.MemberId!.Trim() });

                if (!found.HasValue)
                    throw new ArgumentException("Please enter correct Member Id");

                memberRegistrationId = found.Value;
            }

            string branchFilter = NoFilter;
            if (!memberMode)
            {
                branchFilter = NormalizeIdList(request.BranchIds)
                    ?? throw new ArgumentException("Please select Branch Name");
            }

            long depositTypeId = ParseId(request.DepositTypeId);

            // WebForms: member mode passes collector only for "All"
            long collectorId = memberMode && reportType != "A" ? -1 : ParseId(request.CollectorId);

            var fromAd = await ResolveDateAsync(request.FromDate);
            var toAd = await ResolveDateAsync(request.ToDate);

            string filterExpression = BuildFilterExpression(
                isVerifiedSp, memberRegistrationId, fromAd, toAd, branchFilter, depositTypeId, collectorId);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExp", filterExpression);
            parameters.Add("@SqlFilterExpOrder", string.Empty);   // sorted in memory by ReportSorter

            if (!isVerifiedSp)
            {
                parameters.Add("@SqlFilterExpFrom", $"'{fromAd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}'");
                parameters.Add("@SqlSqlFilterExpTo", $"'{toAd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}'");
            }

            string spName = GetStoredProcedureName(reportType);

            _logger.LogInformation("DepositUnverified SP: {Sp}, Filter: {Filter}", spName, filterExpression);

            var rows = (await connection.QueryAsync<DepositUnverifiedRowDto>(
                new CommandDefinition(
                    spName,
                    parameters,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: CommandTimeoutSeconds))).AsList();

            foreach (var row in rows)
                row.IsVerified = !string.IsNullOrWhiteSpace(row.VerifiedDate);

            return new DepositUnverifiedData
            {
                Rows = rows,
                TotalRecords = rows.Count,
                VerifiedCount = rows.Count(r => r.IsVerified),
                UnverifiedCount = rows.Count(r => !r.IsVerified)
            };
        }

        private static string BuildFilterExpression(
            bool isVerifiedSp, long memberRegistrationId, DateTime fromAd, DateTime toAd,
            string branchFilter, long depositTypeId, long collectorId)
        {
            string memberAlias = isVerifiedSp ? "m" : "MR";
            string accountAlias = isVerifiedSp ? "a" : "MA";

            var filters = new List<string>();

            if (memberRegistrationId != -1)
                filters.Add($" And {memberAlias}.MemMemberRegistrationId = {memberRegistrationId}");

            if (isVerifiedSp)
            {
                var from = fromAd.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
                var to = toAd.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
                filters.Add($" And d.VerifiedDateOn between '{from}' And '{to}' ");
            }

            if (branchFilter != NoFilter)
                filters.Add($" And {accountAlias}.UsmOfficeId in ({branchFilter})");

            if (collectorId != -1)
                filters.Add($" And {accountAlias}.HurCollectorId = {collectorId}");

            if (depositTypeId != -1)
                filters.Add($" And {accountAlias}.SycDepositTypeId = {depositTypeId}");

            return string.Concat(filters);
        }

        private async Task<DateTime> ResolveDateAsync(string? bsDate)
        {
            if (string.IsNullOrWhiteSpace(bsDate) || bsDate == NoFilter)
                return DateTime.Today;

            return await _dateConverter.NepaliToEnglishAsync(bsDate);
        }

        private static string? NormalizeIdList(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var trimmed = value.Replace(" ", "");
            if (trimmed == "-1" || trimmed == "0") return NoFilter;

            if (!IdListPattern.IsMatch(trimmed))
                throw new ArgumentException("Invalid branch selection.");

            return trimmed;
        }

        private static long ParseId(string? value) =>
            long.TryParse(value?.Trim(), out var id) && id > 0 ? id : -1;

        private static string GetStoredProcedureName(string reportType) => reportType switch
        {
            "V" => "sp_5_43_GetDepositStatementVerification",
            "U" => "sp_5_43_GetDepositStatementUnVerifiedReport",
            _ => "sp_5_43_GetAllDepositStatementVerifiedUnVerifiedReport"
        };
    }
}