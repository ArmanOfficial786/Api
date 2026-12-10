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