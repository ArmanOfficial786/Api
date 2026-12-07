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
    public class SavingTypeWiseIndividualBalanceRepository : ISavingTypeWiseIndividualBalance
    {
        private const string NoFilter = "-1";
        private const int ReportCommandTimeoutSeconds = 180;

        private const string SpOpening = "sp_5_43_GetSavingTypeWiseIndividualBalance";
        private const string SpNoOpening = "sp_5_43_GetSavingTypeWiseIndividualBalanceNoOpening";

        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<SavingTypeWiseIndividualBalanceRepository> _logger;

        public SavingTypeWiseIndividualBalanceRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<SavingTypeWiseIndividualBalanceRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<SavingTypeWiseIndividualBalanceData> GetSavingTypeWiseIndividualBalance(
            SavingTypeWiseIndividualBalanceRequest request)
        {
            using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync();

            var fromDateAd = await _dateConverter.NepaliToEnglishAsync(request.FromDate);
            var toDateAd = await _dateConverter.NepaliToEnglishAsync(request.ToDate);
            string fromDate = fromDateAd.ToString("MM/dd/yyyy");
            string toDate = toDateAd.ToString("MM/dd/yyyy");

            // "Same company name" only changes the header, never the data filter
            string branchFilter = NormalizeId(request.BranchId);
            string centerFilter = NormalizeId(request.CollectionCenterId);
            string groupFilter = NormalizeId(request.MemberGroupId);
            string collectorFilter = NormalizeId(request.CollectorId);

            string spName = request.OpeningBalance ? SpOpening : SpNoOpening;

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExp", BuildFilterExpression(fromDate, toDate, branchFilter, centerFilter, groupFilter, collectorFilter));
            parameters.Add("@SqlFilterExpCount", BuildCountFilterExpression(fromDate, toDate, branchFilter));
            parameters.Add("@SqlFilterExpOrderBy", BuildOrderByExpression(request.OrderBy));
            parameters.Add("@SqlFilterExpOpening", BuildOpeningFilterExpression(fromDate, branchFilter));

            var command = new CommandDefinition(
                spName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: ReportCommandTimeoutSeconds);

            try
            {
                var rows = await connection.QueryAsync<SavingTypeWiseIndividualBalanceRowDto>(command);
                return new SavingTypeWiseIndividualBalanceData { Rows = rows.AsList() };
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                _logger.LogError(ex,
                    "SavingTypeWiseIndividualBalance SP {Sp} timed out after {Timeout}s for range {From}-{To}",
                    spName, ReportCommandTimeoutSeconds, fromDate, toDate);
                throw;
            }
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

        private static string BuildFilterExpression(string fromDate, string toDate, string branch, string center, string group, string collector)
        {
            var filters = new List<string>
            {
                $" And t.TransactionOn between '{fromDate}' And '{toDate}' "
            };

            if (branch != NoFilter) filters.Add($" And a.UsmOfficeId in({branch})");
            if (group != NoFilter) filters.Add($" And m.SycMemberGroupId = {group}");
            if (collector != NoFilter) filters.Add($" And a.HurCollectorId = {collector}");
            if (center != NoFilter) filters.Add($" And CC.SycCollectionCenterId in({center})");

            return string.Concat(filters);
        }

        // Legacy uses "between from and to" for BOTH individual SPs
        private static string BuildCountFilterExpression(string fromDate, string toDate, string branch)
        {
            var filters = new List<string>
            {
                $" And a.AccountOpenOn between '{fromDate}' And '{toDate}' "
            };

            if (branch != NoFilter) filters.Add($" And a.UsmOfficeId in({branch})");

            return string.Concat(filters);
        }

        private static string BuildOpeningFilterExpression(string fromDate, string branch)
        {
            var filters = new List<string>
            {
                $" And t.TransactionOn < '{fromDate}' "
            };

            if (branch != NoFilter) filters.Add($" And a.UsmOfficeId in({branch})");

            return string.Concat(filters);
        }

        private static string BuildOrderByExpression(string? orderBy)
        {
            return (orderBy ?? string.Empty).Trim() switch
            {
                "SavingType" => " order by SavingType",
                "Deposit" => " order by Deposit DESC",
                "Withdraw" => " order by Withdraw DESC",
                "Balance" => " order by Balance DESC",
                _ => string.Empty
            };
        }
    }
}