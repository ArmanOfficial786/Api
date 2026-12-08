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
    public class MemberPenaltyDepositWithdrawRepository : IMemberPenaltyDepositWithdraw
    {
        private const string NoFilter = "-1";
        private const int CommandTimeoutSeconds = 180;

        // Legacy BLL: Penalty uses its own SP, Deposit / Withdraw / Balance share another
        private const string SpPenalty = "sp_5_43_GetMemberPenaltyDetails";
        private const string SpDepositWithdrawBalance = "sp_5_43_GetMemberPenaltyDepositWithdrawBalance";

        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<MemberPenaltyDepositWithdrawRepository> _logger;

        public MemberPenaltyDepositWithdrawRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<MemberPenaltyDepositWithdrawRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<MemberPenaltyDepositWithdrawData> GetMemberPenaltyDepositWithdrawReport(
            MemberPenaltyDepositWithdrawRequest request)
        {
            bool isPenalty = request.TransactionType == 1;

            var fromAd = await ToEnglishAsync(request.FromDate, "From Date");
            var toAd = await ToEnglishAsync(request.ToDate, "To Date");

            // legacy: " And AT.TransactionOn between 'yyyy-MM-dd' AND 'yyyy-MM-dd' "
            string dateFilter =
                $" And AT.TransactionOn between '{fromAd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}' " +
                $"AND '{toAd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}' ";

            // legacy: "AND AT.UsmOfficeId in ( ids )" (the page requires at least one office)
            var branches = NormalizeIdList(request.BranchIds)
                ?? throw new ArgumentException("select Branch Office");
            string officeFilter = branches == NoFilter ? string.Empty : $" AND AT.UsmOfficeId in ({branches})";

            // legacy: 1 Penalty, 2 Deposit, 3 Withdraw, otherwise Balance
            string amountColumn = request.TransactionType switch
            {
                1 => "PenaltyAmount",
                2 => "DepositAmount",
                3 => "WithdrawAmount",
                4 => "BalanceAmount",
                _ => throw new ArgumentException("Invalid report type.")
            };
            string amountFilter =
                $" AND {amountColumn} >= {request.Amount.ToString(CultureInfo.InvariantCulture)}";

            var parameters = new DynamicParameters();
            parameters.Add("@SqlOfficeFilter", officeFilter);
            parameters.Add("@SqlDateFilter", dateFilter);
            parameters.Add("@SqlAmountFilter", amountFilter);
            parameters.Add("@SqlFilterExpOrderBy", string.Empty);   // sorted in memory by ReportSorter

            string spName = isPenalty ? SpPenalty : SpDepositWithdrawBalance;

            _logger.LogInformation(
                "MemberPenaltyDepositWithdraw SP: {Sp} | Office: [{Office}] | Date: [{Date}] | Amount: [{Amount}]",
                spName, officeFilter, dateFilter, amountFilter);

            using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync();

            var rawRows = await connection.QueryAsync(new CommandDefinition(
                spName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: CommandTimeoutSeconds));

            var list = new List<MemberPenaltyDepositWithdrawRowDto>();
            foreach (var raw in rawRows)
            {
                var dict = (IDictionary<string, object>)raw;

                list.Add(new MemberPenaltyDepositWithdrawRowDto
                {
                    MemberId = GetString(dict, "MemberId"),
                    MemberName = GetString(dict, "MemberName"),
                    Address = GetString(dict, "MemberAddress"),
                    Contact = GetString(dict, "Contact"),
                    // Penalty SP returns only PenaltyAmount; the other SP returns the three below
                    PenaltyAmount = isPenalty ? GetDecimal(dict, "PenaltyAmount") : 0m,
                    DepositAmount = isPenalty ? 0m : GetDecimal(dict, "DepositAmount"),
                    WithdrawAmount = isPenalty ? 0m : GetDecimal(dict, "WithdrawAmount"),
                    BalanceAmount = isPenalty ? 0m : GetDecimal(dict, "BalanceAmount")
                });
            }

            return new MemberPenaltyDepositWithdrawData
            {
                Rows = list,
                TotalRecords = list.Count,
                TotalPenalty = list.Sum(x => x.PenaltyAmount),
                TotalDeposit = list.Sum(x => x.DepositAmount),
                TotalWithdraw = list.Sum(x => x.WithdrawAmount),
                TotalBalance = list.Sum(x => x.BalanceAmount)
            };
        }

        // A wrong date is an error, never a silent fallback to another range
        private async Task<DateTime> ToEnglishAsync(string? bsDate, string label)
        {
            if (string.IsNullOrWhiteSpace(bsDate) || bsDate == NoFilter)
                throw new ArgumentException($"{label} is required");

            try
            {
                return await _dateConverter.NepaliToEnglishAsync(bsDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Date conversion failed for {Label}: {Date}", label, bsDate);
                throw new ArgumentException($"Invalid {label}");
            }
        }

        // "1, 2,3" -> "1,2,3"; null when empty; "-1"/"0" -> all offices
        private static string? NormalizeIdList(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var trimmed = value.Replace(" ", "");
            if (trimmed == NoFilter || trimmed == "0") return NoFilter;

            if (!IdListPattern.IsMatch(trimmed))
                throw new ArgumentException("Invalid branch selection.");

            return trimmed;
        }

        private static string? GetString(IDictionary<string, object> dict, string key) =>
            dict.TryGetValue(key, out var val) && val != null && val != DBNull.Value ? val.ToString() : null;

        private static decimal GetDecimal(IDictionary<string, object> dict, string key)
        {
            if (!dict.TryGetValue(key, out var val) || val == null || val == DBNull.Value) return 0m;

            try { return Convert.ToDecimal(val, CultureInfo.InvariantCulture); }
            catch { return 0m; }
        }
    }
}
