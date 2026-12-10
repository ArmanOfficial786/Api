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
    public class DepositWithdrawMaxAmountRangeRepository : IDepositWithdrawMaxAmountRange
    {
        private const string NoFilter = "-1";
        private const int CommandTimeoutSeconds = 180;

        private static readonly Regex IdPattern = new(@"^\d+$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<DepositWithdrawMaxAmountRangeRepository> _logger;

        public DepositWithdrawMaxAmountRangeRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<DepositWithdrawMaxAmountRangeRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<DepositWithdrawMaxAmountData> GetDepositWithdrawMaxAmountRange(DepositWithdrawMaxAmountRangeRequest request)
        {
            // webform rules: both dates are required, and an office selection is required
            if (string.IsNullOrWhiteSpace(request.FromDate) || request.FromDate == NoFilter ||
                string.IsNullOrWhiteSpace(request.ToDate) || request.ToDate == NoFilter)
                throw new ArgumentException("From Date and To Date are required");

            string branchFilter = NormalizeIdList(request.BranchIds);

            using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync();

            // --- Date filter ---
            // yyyyMMdd is read the same way whatever the SQL Server language / DATEFORMAT is
            var fromAd = await _dateConverter.NepaliToEnglishAsync(request.FromDate);
            var toAd = await _dateConverter.NepaliToEnglishAsync(request.ToDate);
            var sqlDateFilter =
                $" And AT.TransactionOn between '{fromAd.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}' " +
                $"AND '{toAd.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}' ";

            // --- Office filter (same text as the webform) ---
            var sqlOfficeFilter = branchFilter == NoFilter
                ? string.Empty
                : "AND AT.UsmOfficeId in ( " + branchFilter + " )";

            // --- Amount filter ---
            // webform: 1 = Deposit, 2 = Withdraw, anything else = Both
            var amount = request.Amount.ToString(CultureInfo.InvariantCulture);
            var sqlAmountFilter = request.TransactionType switch
            {
                1 => $" And DepositAmount >= {amount}",
                2 => $" And WithdrawAmount >= {amount}",
                _ => $" And (DepositAmount >= {amount} OR WithdrawAmount >= {amount})"
            };

            // --- Order by: sorted in memory by ReportSorter ---
            var parameters = new DynamicParameters();
            parameters.Add("@SqlOfficeFilter", sqlOfficeFilter);
            parameters.Add("@SqlDateFilter", sqlDateFilter);
            parameters.Add("@SqlAmountFilter", sqlAmountFilter);
            parameters.Add("@SqlFilterExpOrderBy", string.Empty);

            _logger.LogInformation(
                "DepositWithdrawMaxAmountRange SP params -> OfficeFilter: [{OfficeFilter}] DateFilter: [{DateFilter}] AmountFilter: [{AmountFilter}]",
                sqlOfficeFilter, sqlDateFilter, sqlAmountFilter);

            var rawRows = await connection.QueryAsync(
                new CommandDefinition(
                    "sp_5_43_GetDepositWithdrawMaximumAmountRange",
                    parameters,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: CommandTimeoutSeconds));

            var list = new List<DepositWithdrawMaxAmountRowDto>();
            foreach (var r in rawRows)
            {
                var dict = (IDictionary<string, object>)r;
                var memberId = GetString(dict, "MemberId");

                // the date comes back under different names / types depending on the SP:
                // use the BS text column when there is one, otherwise whatever the SP returns
                var transactionDateBs = DateText(
                    GetValue(dict, "TransactionDateBs") ?? GetValue(dict, "TransactionDate") ?? GetValue(dict, "Date"));

                // a real AD date when the SP gives one; a BS text is converted below
                DateTime? transactionDate = GetDateTime(dict, "TransactionDate") ?? GetDateTime(dict, "Date");
                if (transactionDate == null && !string.IsNullOrEmpty(transactionDateBs))
                {
                    try
                    {
                        transactionDate = await _dateConverter.NepaliToEnglishAsync(transactionDateBs);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "Failed to convert BS date {BsDate} to AD for MemberId {MemberId}",
                            transactionDateBs, memberId);
                    }
                }

                list.Add(new DepositWithdrawMaxAmountRowDto
                {
                    MemberId = memberId,
                    MemberName = GetString(dict, "MemberName"),
                    AccountNo = GetString(dict, "AccountNo"),
                    TransactionDate = transactionDate,
                    TransactionDateBs = transactionDateBs,
                    DepositAmount = GetDecimal(dict, "DepositAmount"),
                    WithdrawAmount = GetDecimal(dict, "WithdrawAmount"),
                    Particulars = GetString(dict, "Particulars") ?? GetString(dict, "Narration") ?? GetString(dict, "Description")
                });
            }

            _logger.LogInformation("DepositWithdrawMaxAmountRange returned {Count} rows", list.Count);

            return new DepositWithdrawMaxAmountData
            {
                Rows = list,
                TotalRecords = list.Count,
                TotalDeposit = list.Sum(x => x.DepositAmount),
                TotalWithdraw = list.Sum(x => x.WithdrawAmount)
            };
        }

        // ── branch list ──
        // "3,5" -> "3,5";  "-1,3,5" -> "3,5" ("All" is not a branch);  "-1" alone -> no filter;
        // empty -> "select Branch Office";  anything that is not a number -> "Invalid branch selection."
        // (the list is concatenated into the SP's SQL text, so only numbers may get through)
        private static string NormalizeIdList(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("select Branch Office");

            var ids = new List<long>();
            foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (part == "-1" || part == "0") continue;

                if (!IdPattern.IsMatch(part) || !long.TryParse(part, out var id))
                    throw new ArgumentException("Invalid branch selection.");

                if (!ids.Contains(id)) ids.Add(id);
            }

            return ids.Count == 0 ? NoFilter : string.Join(",", ids);
        }

        // ── row helpers ──

        private static object? GetValue(IDictionary<string, object> dict, string key) =>
            dict.TryGetValue(key, out var val) && val != null && val != DBNull.Value ? val : null;

        private static string? GetString(IDictionary<string, object> dict, string key) =>
            GetValue(dict, key)?.ToString();

        private static decimal GetDecimal(IDictionary<string, object> dict, string key) =>
            GetValue(dict, key) is { } val ? Convert.ToDecimal(val) : 0m;

        // text of a date value: a text stays as it is, a real date prints as yyyy/MM/dd
        private static string? DateText(object? value) => value switch
        {
            null => null,
            DateTime d => d.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
            DateTimeOffset o => o.DateTime.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
            _ => value.ToString()
        };

        // never throws: a BS-format text such as "2081/04/32" is not a valid Gregorian date and returns null
        private static DateTime? GetDateTime(IDictionary<string, object> dict, string key)
        {
            var val = GetValue(dict, key);
            if (val == null) return null;

            if (val is DateTime dt) return dt;
            if (val is DateTimeOffset dto) return dto.DateTime;

            if (val is string s)
                return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;

            try { return Convert.ToDateTime(val); }
            catch { return null; }
        }
    }
}