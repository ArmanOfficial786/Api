//using Dapper;
//using Microsoft.Data.SqlClient;
//using Microsoft.EntityFrameworkCore;
//using NexgenCosysReport.DbContext;
//using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
//using NexgenCosysReport.Inteface.ServiceInterface.Common;
//using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
//using System.Data;
//using System.Text.RegularExpressions;

//namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
//{
//    public class SavingTypeWiseBalanceRepository : ISavingTypeWiseBalance
//    {
//        private readonly AppDbContext _context;
//        private readonly IDateConverterService _dateConverter;
//        private readonly ILogger<SavingTypeWiseBalanceRepository> _logger;

//        private const string NoFilter = "-1";
//        private const int ReportCommandTimeoutSeconds = 180;

//        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

//        public SavingTypeWiseBalanceRepository(
//            AppDbContext context,
//            IDateConverterService dateConverter,
//            ILogger<SavingTypeWiseBalanceRepository> logger)
//        {
//            _context = context;
//            _dateConverter = dateConverter;
//            _logger = logger;
//        }

//        public async Task<SavingTypeWiseBalanceData> GetSavingTypeWiseBalance(SavingTypeWiseBalanceRequest request)
//        {
//            var connectionString = _context.Database.GetConnectionString();
//            using var connection = new SqlConnection(connectionString);
//            await connection.OpenAsync();

//            var fromDateAd = await _dateConverter.NepaliToEnglishAsync(request.FromDate);
//            var toDateAd = await _dateConverter.NepaliToEnglishAsync(request.ToDate);
//            string fromDateStr = fromDateAd.ToString("MM/dd/yyyy");
//            string toDateStr = toDateAd.ToString("MM/dd/yyyy");

//            string branchFilter = NormalizeId(request.BranchId);
//            string centerFilter = NormalizeId(request.CollectionCenterId);
//            string groupFilter = NormalizeId(request.MemberGroupId);
//            string collectorFilter = NormalizeId(request.CollectorId);

//            string orderByClause = MapOrderBy(request.OrderBy);

//            string spName = request.OpeningBalance
//                ? "sp_5_43_GetSavingTypeWiseBalance1"
//                : "sp_5_43_GetSavingTypeWiseBalanceNoOpening";

//            string sqlFilterExp = BuildFilterExpression(fromDateStr, toDateStr, branchFilter, centerFilter, groupFilter, collectorFilter);
//            string sqlFilterExpCount = BuildCountFilterExpression(toDateStr, branchFilter);
//            string sqlFilterExpOrderBy = $" order by {orderByClause}";
//            string sqlFilterExpOpening = BuildOpeningFilterExpression(fromDateStr, branchFilter);

//            _logger.LogDebug(
//                "SavingTypeWiseBalance filters -> Exp: {Exp} | Count: {Count} | Opening: {Opening} | OrderBy: {OrderBy} | SP: {Sp}",
//                sqlFilterExp, sqlFilterExpCount, sqlFilterExpOpening, sqlFilterExpOrderBy, spName);

//            var parameters = new DynamicParameters();
//            parameters.Add("@SqlFilterExp", sqlFilterExp);
//            parameters.Add("@SqlFilterExpCount", sqlFilterExpCount);
//            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);
//            parameters.Add("@SqlFilterExpOpening", sqlFilterExpOpening);

//            var command = new CommandDefinition(
//                spName,
//                parameters,
//                commandType: CommandType.StoredProcedure,
//                commandTimeout: ReportCommandTimeoutSeconds);

//            IEnumerable<SavingTypeWiseBalanceRowDto> rows;
//            try
//            {
//                rows = await connection.QueryAsync<SavingTypeWiseBalanceRowDto>(command);
//            }
//            catch (SqlException ex) when (ex.Number == -2)
//            {
//                _logger.LogError(ex,
//                    "SavingTypeWiseBalance SP timed out after {Timeout}s for range {From}-{To}, branch {Branch}",
//                    ReportCommandTimeoutSeconds, fromDateStr, toDateStr, branchFilter);
//                throw;
//            }

//            var list = rows.AsList();

//            decimal AmountOf(SavingTypeWiseBalanceRowDto r) => request.OpeningBalance ? r.Closing : r.Balance;

//            decimal percentBase = list.Sum(AmountOf);
//            if (request.PercentageBalance && percentBase != 0)
//            {
//                foreach (var row in list)
//                {
//                    row.Percentage = AmountOf(row) / percentBase * 100;
//                }
//            }

//            return new SavingTypeWiseBalanceData
//            {
//                Rows = list,
//                TotalOpening = list.Sum(r => r.Opening),
//                TotalDeposit = list.Sum(r => r.Deposit),
//                TotalWithdraw = list.Sum(r => r.Withdraw),
//                TotalBalance = list.Sum(r => r.Balance),
//                TotalClosing = list.Sum(r => r.Closing),
//                TotalRecords = list.Count
//            };
//        }

//        private static string NormalizeId(string? value)
//        {
//            if (string.IsNullOrWhiteSpace(value)) return NoFilter;
//            var trimmed = value.Replace(" ", "");
//            if (trimmed == "0" || trimmed == NoFilter) return NoFilter;
//            if (!IdListPattern.IsMatch(trimmed))
//                throw new ArgumentException("Invalid id filter.");
//            return trimmed;
//        }

//        private static string BuildFilterExpression(string fromDate, string toDate, string branchFilter, string centerFilter, string groupFilter, string collectorFilter)
//        {
//            var filters = new List<string>
//            {
//                $" And t.TransactionOn between '{fromDate}' And '{toDate}'"
//            };

//            if (branchFilter != NoFilter)
//                filters.Add($" And a.UsmOfficeId in({branchFilter})");

//            if (groupFilter != NoFilter)
//                filters.Add($" And m.SycMemberGroupId = {groupFilter}");

//            if (collectorFilter != NoFilter)
//                filters.Add($" And a.HurCollectorId = {collectorFilter}");

//            if (centerFilter != NoFilter)
//                filters.Add($" And CC.SycCollectionCenterId in({centerFilter})");

//            return string.Join(" ", filters);
//        }

//        private static string BuildCountFilterExpression(string toDate, string branchFilter)
//        {
//            var filters = new List<string>
//            {
//                $" And a.AccountOpenOn <= '{toDate}'"
//            };

//            if (branchFilter != NoFilter)
//                filters.Add($" And a.UsmOfficeId in({branchFilter})");

//            return string.Join(" ", filters);
//        }

//        private static string BuildOpeningFilterExpression(string fromDate, string branchFilter)
//        {
//            var filters = new List<string>
//            {
//                $" And t.TransactionOn < '{fromDate}'"
//            };

//            if (branchFilter != NoFilter)
//                filters.Add($" And a.UsmOfficeId in({branchFilter})");

//            return string.Join(" ", filters);
//        }

//        private static string MapOrderBy(string? orderBy)
//        {
//            return (orderBy ?? string.Empty).Trim() switch
//            {
//                "Deposit" or "जमा" => "Deposit DESC",
//                "Withdraw" or "निकाल्नु" => "Withdraw DESC",
//                "Balance" or "रकम" => "Balance DESC",
//                _ => "SavingType"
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
using System.Text.RegularExpressions;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    public class SavingTypeWiseBalanceRepository : ISavingTypeWiseBalance
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<SavingTypeWiseBalanceRepository> _logger;

        private const string NoFilter = "-1";
        private const int ReportCommandTimeoutSeconds = 180;

        private const string SpOpening = "sp_5_43_GetSavingTypeWiseBalance1";
        private const string SpNoOpening = "sp_5_43_GetSavingTypeWiseBalanceNoOpening";

        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        public SavingTypeWiseBalanceRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<SavingTypeWiseBalanceRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<SavingTypeWiseBalanceData> GetSavingTypeWiseBalance(SavingTypeWiseBalanceRequest request)
        {
            var connectionString = _context.Database.GetConnectionString();
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var fromDateAd = await _dateConverter.NepaliToEnglishAsync(request.FromDate);
            var toDateAd = await _dateConverter.NepaliToEnglishAsync(request.ToDate);
            string fromDateStr = fromDateAd.ToString("MM/dd/yyyy");
            string toDateStr = toDateAd.ToString("MM/dd/yyyy");

            string branchFilter = NormalizeId(request.BranchId);
            string centerFilter = NormalizeId(request.CollectionCenterId);
            string groupFilter = NormalizeId(request.MemberGroupId);
            string collectorFilter = NormalizeId(request.CollectorId);

            string spName = request.OpeningBalance ? SpOpening : SpNoOpening;

            string sqlFilterExp = BuildFilterExpression(fromDateStr, toDateStr, branchFilter, centerFilter, groupFilter, collectorFilter);
            string sqlFilterExpCount = BuildCountFilterExpression(toDateStr, branchFilter);
            string sqlFilterExpOrderBy = BuildOrderByExpression(request.OrderBy);
            string sqlFilterExpOpening = BuildOpeningFilterExpression(fromDateStr, branchFilter);

            _logger.LogDebug(
                "SavingTypeWiseBalance filters -> Exp: {Exp} | Count: {Count} | Opening: {Opening} | OrderBy: {OrderBy} | SP: {Sp}",
                sqlFilterExp, sqlFilterExpCount, sqlFilterExpOpening, sqlFilterExpOrderBy, spName);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExp", sqlFilterExp);
            parameters.Add("@SqlFilterExpCount", sqlFilterExpCount);
            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);
            parameters.Add("@SqlFilterExpOpening", sqlFilterExpOpening);

            var command = new CommandDefinition(
                spName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: ReportCommandTimeoutSeconds);

            IEnumerable<SavingTypeWiseBalanceRowDto> rows;
            try
            {
                rows = await connection.QueryAsync<SavingTypeWiseBalanceRowDto>(command);
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                _logger.LogError(ex,
                    "SavingTypeWiseBalance SP {Sp} timed out after {Timeout}s for range {From}-{To}, branch {Branch}",
                    spName, ReportCommandTimeoutSeconds, fromDateStr, toDateStr, branchFilter);
                throw;
            }

            var list = rows.AsList();

            decimal AmountOf(SavingTypeWiseBalanceRowDto r) => request.OpeningBalance ? r.Closing : r.Balance;

            decimal percentBase = list.Sum(r => AmountOf(r));
            if (request.PercentageBalance && percentBase != 0)
            {
                foreach (var row in list)
                {
                    row.Percentage = AmountOf(row) / percentBase * 100;
                }
            }

            return new SavingTypeWiseBalanceData
            {
                Rows = list,
                TotalOpening = list.Sum(r => r.Opening),
                TotalDeposit = list.Sum(r => r.Deposit),
                TotalWithdraw = list.Sum(r => r.Withdraw),
                TotalBalance = list.Sum(r => r.Balance),
                TotalClosing = list.Sum(r => r.Closing),
                TotalRecords = list.Count
            };
        }

        private static string NormalizeId(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return NoFilter;
            var trimmed = value.Replace(" ", "");
            if (trimmed == "0" || trimmed == NoFilter) return NoFilter;
            if (!IdListPattern.IsMatch(trimmed))
                throw new ArgumentException("Invalid id filter.");
            return trimmed;
        }

        private static string BuildFilterExpression(string fromDate, string toDate, string branchFilter, string centerFilter, string groupFilter, string collectorFilter)
        {
            var filters = new List<string>
            {
                $" And t.TransactionOn between '{fromDate}' And '{toDate}' "
            };

            if (branchFilter != NoFilter)
                filters.Add($" And a.UsmOfficeId in({branchFilter})");

            if (groupFilter != NoFilter)
                filters.Add($" And m.SycMemberGroupId = {groupFilter}");

            if (collectorFilter != NoFilter)
                filters.Add($" And a.HurCollectorId = {collectorFilter}");

            if (centerFilter != NoFilter)
                filters.Add($" And CC.SycCollectionCenterId in({centerFilter})");

            return string.Concat(filters);
        }

        private static string BuildCountFilterExpression(string toDate, string branchFilter)
        {
            var filters = new List<string>
            {
                $" And a.AccountOpenOn <= '{toDate}' "
            };

            if (branchFilter != NoFilter)
                filters.Add($" And a.UsmOfficeId in({branchFilter})");

            return string.Concat(filters);
        }

        private static string BuildOpeningFilterExpression(string fromDate, string branchFilter)
        {
            var filters = new List<string>
            {
                $" And t.TransactionOn < '{fromDate}' "
            };

            if (branchFilter != NoFilter)
                filters.Add($" And a.UsmOfficeId in({branchFilter})");

            return string.Concat(filters);
        }

        private static string BuildOrderByExpression(string? orderBy)
        {
            return (orderBy ?? string.Empty).Trim() switch
            {
                "SavingType" or "बचत प्रकार" => " order by SavingType",
                "Deposit" or "जमा" => " order by Deposit DESC",
                "Withdraw" or "निकाल्नु" => " order by Withdraw DESC",
                "Balance" or "रकम" => " order by Balance DESC",
                _ => string.Empty
            };
        }
    }
}