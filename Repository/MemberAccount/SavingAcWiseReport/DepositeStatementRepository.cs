using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using System.Data;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    /// <summary>Deposit statement report (webform: DepositStatementReport.aspx.cs / btnViewReport_Click).</summary>
    public class DepositStatementRepository : IDepositeStatement
    {
        private const string SqlDateFormat = "MM/dd/yyyy";

        // the interest branch of the SP builds a calendar row by row, so it needs more than the 30s default
        private const int HeavySpTimeoutSeconds = 300;

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;

        public DepositStatementRepository(AppDbContext context, IDateConverterService dateConverter)
        {
            _context = context;
            _dateConverter = dateConverter;
        }

        private SqlConnection NewConnection() => new(_context.Database.GetConnectionString());

        private sealed record AccountInfo(long MamAccountOpeningId, long? UsmOfficeId, string? OfficeName, decimal? InterestPayable);

        // ═══════════════════════════════════════════════════════════════════
        // 1. validate the account  2. load everything in parallel  3. build the result
        // ═══════════════════════════════════════════════════════════════════
        public async Task<DepositStatementData> GetDepositStatement(DepositStatementRequestDto request)
        {
            var account = await GetAccount(request.AccountNo)
                ?? throw new ArgumentException($"Account not found for AccountNo '{request.AccountNo}'");

            var fromDate = (await _dateConverter.NepaliToEnglishAsync(request.FromDateBs)).ToString(SqlDateFormat);
            var toDate = (await _dateConverter.NepaliToEnglishAsync(request.ToDateBs)).ToString(SqlDateFormat);

            var statementTask = GetStatement(request, fromDate, toDate);
            var memberTask = GetMemberDetail(account.MamAccountOpeningId, request.Language);
            var verifiedTask = GetVerifiedTillBs(request.AccountNo);
            var interestTask = request.EnableInterest || request.ViewInterest
                ? GetInterestAndTax(account, toDate)
                : Task.FromResult((Interest: 0m, Tax: 0m));

            await Task.WhenAll(statementTask, memberTask, verifiedTask, interestTask);

            var (openingBalance, closingBalance, rows) = await statementTask;
            var verifiedTillBs = await verifiedTask;
            var (interest, tax) = await interestTask;

            return new DepositStatementData
            {
                Rows = rows,
                MemberDetail = await memberTask,
                OpeningBalance = openingBalance,
                ClosingBalance = closingBalance,
                InterestAmount = interest,
                TaxAmount = tax,
                AccountNo = request.AccountNo,
                FromDateBs = request.FromDateBs,
                ToDateBs = request.ToDateBs,
                HasVerification = !string.IsNullOrEmpty(verifiedTillBs),
                VerifiedTillBs = verifiedTillBs,
                OfficeId = account.UsmOfficeId,
                OfficeName = account.OfficeName,
                TotalRecords = rows.Count,
                MamAccountOpeningId = account.MamAccountOpeningId
            };
        }

        // ═══════════════════════════════════════════════════════════════════
        // Account: id, office and interest payable in one query
        // ═══════════════════════════════════════════════════════════════════
        private async Task<AccountInfo?> GetAccount(string accountNo)
        {
            const string sql = @"
                SELECT TOP 1 a.MamAccountOpeningId, a.UsmOfficeId, o.OfficeName, a.InterestPayable
                FROM MamAccountOpening a
                LEFT JOIN UsmOffice o ON o.UsmOfficeId = a.UsmOfficeId
                WHERE a.AccountNo = @AccountNo
                  AND (a.IsDeleted IS NULL OR a.IsDeleted = 0)
                ORDER BY a.MamAccountOpeningId DESC";

            using var connection = NewConnection();
            return await connection.QueryFirstOrDefaultAsync<AccountInfo>(sql, new { AccountNo = accountNo });
        }

        // ═══════════════════════════════════════════════════════════════════
        // Statement rows + opening/closing balance
        // ═══════════════════════════════════════════════════════════════════
        private async Task<(decimal Opening, decimal Closing, List<DepositStatementRowDto> Rows)> GetStatement(
            DepositStatementRequestDto request, string fromDate, string toDate)
        {
            var spName = request.Language == "Nepali"
                ? (request.CustomNarration ? "sp_5_43_GetDepositStatementNepaliCustum" : "sp_5_43_GetDepositStatementNepali")
                : "sp_5_43_GetDepositStatement";

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFromDate", fromDate);
            parameters.Add("@SqlTodate", toDate);
            parameters.Add("@SqlAccountNo", request.AccountNo);
            parameters.Add("@SqlInterest", request.EnableInterest ? 1 : 0);   // "Generate Interest"
            parameters.Add("@SqlEntryBy", request.EntryBy ? 1 : 0);
            parameters.Add("@OpeningBalance", dbType: DbType.Double, direction: ParameterDirection.Output);
            parameters.Add("@ClosingBalance", dbType: DbType.Double, direction: ParameterDirection.Output);

            using var connection = NewConnection();

            // read as dynamic: the SP returns date/numeric columns that the DTO keeps as display strings
            var rawRows = await connection.QueryAsync(
                spName, parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: HeavySpTimeoutSeconds);

            // with interest on, the SP returns a row for every calendar day. Keep a row if it has a
            // transaction OR carries interest (the SP puts the day's interest on its last row), so the
            // interest rows are no longer thrown away. "!= 0" keeps negative adjustments too.
            var rows = rawRows
                .Select(r => MapRow((IDictionary<string, object>)r))
                .Where(r => !string.IsNullOrWhiteSpace(r.Particulars)
                            || (r.Deposit ?? 0) != 0
                            || (r.Withdraw ?? 0) != 0
                            || (r.Interest ?? 0) != 0)
                .ToList();

            return (
                Convert.ToDecimal(parameters.Get<double?>("@OpeningBalance") ?? 0),
                Convert.ToDecimal(parameters.Get<double?>("@ClosingBalance") ?? 0),
                rows);
        }

        // SP columns: TransactionOn, TransactionOnBs, Description, DepositAmount, WithdrawlAmount,
        //             Balance, TN, ValueDateOn, ValueDateOnBs
        //             + Interest (interest on), + InterestRate (interest on, daily-minimum type only)
        private static DepositStatementRowDto MapRow(IDictionary<string, object> row)
        {
            object? Get(string column) =>
                row.TryGetValue(column, out var value) && value is not DBNull ? value : null;

            // with "Entry By" ticked the SP appends " EntryBy: <name>" to the description
            var (particulars, entryBy) = SplitEntryBy(Get("Description")?.ToString());
            var tn = ToDecimal(Get("TN"));

            return new DepositStatementRowDto
            {
                Date = ToDateText(Get("TransactionOn")),
                DateBs = Get("TransactionOnBs")?.ToString(),
                ValueDate = ToDateText(Get("ValueDateOn")),
                ValueDateBs = Get("ValueDateOnBs")?.ToString(),
                Particulars = particulars,
                EntryBy = entryBy,
                Deposit = ToDecimal(Get("DepositAmount")),
                Withdraw = ToDecimal(Get("WithdrawlAmount")),
                Balance = ToDecimal(Get("Balance")) ?? 0,
                Interest = ToDecimal(Get("Interest")),            // null when the column is absent
                InterestRate = ToDecimal(Get("InterestRate")),    // null for the monthly type
                BillNo = tn is null or 0 ? null : tn.Value.ToString("0")   // interest/tax rows have no bill no
            };
        }

        private static (string? Particulars, string? EntryBy) SplitEntryBy(string? description)
        {
            const string marker = " EntryBy: ";

            var index = description?.IndexOf(marker, StringComparison.OrdinalIgnoreCase) ?? -1;
            return index < 0
                ? (description, null)
                : (description![..index], description[(index + marker.Length)..]);
        }

        private static string? ToDateText(object? value) =>
            value is DateTime date ? date.ToString(SqlDateFormat) : value?.ToString();

        private static decimal? ToDecimal(object? value) =>
            value is null ? null : Convert.ToDecimal(value);

        // ═══════════════════════════════════════════════════════════════════
        // Member block at the top of the report (columns bind by name to DepositStatementMemberDetailDto)
        // ═══════════════════════════════════════════════════════════════════
        private async Task<DepositStatementMemberDetailDto?> GetMemberDetail(long accountId, string language)
        {
            var spName = language == "Nepali"
                ? "sp_5_43_GetDepositStatementMemberDetailsNepali"
                : "sp_5_43_GetDepositStatementMemberDetails";

            using var connection = NewConnection();
            return await connection.QueryFirstOrDefaultAsync<DepositStatementMemberDetailDto>(
                spName,
                new { SqlFilterExpDetails = $" And a.MamAccountOpeningId = {accountId}" },
                commandType: CommandType.StoredProcedure);
        }

        // ═══════════════════════════════════════════════════════════════════
        // Interest and tax up to the To Date (+ interest payable already on the account)
        // webform: cAcoTransaction.GetInterestAndTax + mamAccountOpening.InterestPayable
        // ═══════════════════════════════════════════════════════════════════
        private async Task<(decimal Interest, decimal Tax)> GetInterestAndTax(AccountInfo account, string toDate)
        {
            var parameters = new DynamicParameters();
            parameters.Add("@SqlInterestDate", toDate);
            parameters.Add("@SqlMamAccountOpeningId", account.MamAccountOpeningId.ToString());
            parameters.Add("@finalInterestAmount", dbType: DbType.Double, direction: ParameterDirection.Output);
            parameters.Add("@finalTaxAmount", dbType: DbType.Double, direction: ParameterDirection.Output);
            parameters.Add("@closingBalance", dbType: DbType.Double, direction: ParameterDirection.Output);

            using var connection = NewConnection();
            await connection.QueryAsync(
                "sp_5_43_GetInterestCalculationSingleAC", parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: HeavySpTimeoutSeconds);

            var interest = Convert.ToDecimal(parameters.Get<double?>("@finalInterestAmount") ?? 0);
            var tax = Convert.ToDecimal(parameters.Get<double?>("@finalTaxAmount") ?? 0);

            if (account.InterestPayable > 0)
                interest += account.InterestPayable.Value;

            return (interest, tax);
        }

        // ═══════════════════════════════════════════════════════════════════
        // "Passbook Verified Till" (webform: Max(VerifiedToDateOnBs) of the account)
        // ═══════════════════════════════════════════════════════════════════
        private async Task<string?> GetVerifiedTillBs(string accountNo)
        {
            const string sql = @"
                SELECT MAX(v.VerifiedToDateOnBs)
                FROM MamDepositStatementVerification v
                INNER JOIN MamAccountOpening a ON a.MamAccountOpeningId = v.MamAccountOpeningId
                WHERE a.AccountNo = @AccountNo";

            using var connection = NewConnection();
            return await connection.ExecuteScalarAsync<string?>(sql, new { AccountNo = accountNo });
        }
    }
}