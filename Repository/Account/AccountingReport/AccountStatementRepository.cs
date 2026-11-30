//using Dapper;
//using NexgenCosysReport.DbContext;
//using Microsoft.Data.SqlClient;
//using Microsoft.EntityFrameworkCore;
//using NexgenCosysReport.Inteface.ServiceInterface.Common;
//using System.Data;
//using NexgenCosysReport.Dtos.RequestDtos.Account.AccountingReport;
//using NexgenCosysReport.Inteface.ServiceInterface.Account.AccountingReport;

//namespace NexgenCosysReport.Repository.Account.AccountingReport
//{
//    public class AccountStatementRepository : IAccountStatement
//    {
//        private readonly AppDbContext _context;
//        private readonly IDateConverterService _dateConverter;

//        public AccountStatementRepository(AppDbContext context, IDateConverterService dateConverter)
//        {
//            _context = context;
//            _dateConverter = dateConverter;
//        }

//        // --------------------------------------------------------------
//        // @SqlFilterExp
//        // Appended inside SP WHERE vp.IsActive=1 + @SqlFilterExp
//        // Uses v.VoucherOn (NOT v.VoucherDate)
//        // --------------------------------------------------------------
//        private async Task<string> BuildSqlFilterExp(AccountStatementRequest request)
//        {
//            var filter = string.Empty;

//            if (!string.IsNullOrEmpty(request.FromDate) && !string.IsNullOrEmpty(request.ToDate) && request.FromDate != "-1" && request.ToDate != "-1")
//            {
//                string fromDateAd = await _dateConverter.BsToAdStringAsync(request.FromDate);
//                string toDateAd = await _dateConverter.BsToAdStringAsync(request.ToDate);

//                if (!string.IsNullOrEmpty(fromDateAd) && !string.IsNullOrEmpty(toDateAd))
//                {
//                    filter += $" AND v.VoucherOn BETWEEN '{fromDateAd}' AND '{toDateAd}'";
//                }
//            }

//            if (!string.IsNullOrEmpty(request.BranchSelected) &&
//              request.BranchSelected != "-1" &&
//              request.BranchSelected != "string")
//            {
//                filter += $" AND v.UsmOfficeId IN ({request.BranchSelected})";
//            }

//            return filter;
//        }

//        // --------------------------------------------------------------
//        // @SqlFilterExpOrderBy
//        // Column names must match the SP final SELECT aliases
//        // --------------------------------------------------------------
//        private string BuildSqlFilterExpOrderBy(AccountStatementRequest request)
//        {
//            if (string.IsNullOrEmpty(request.OrderBy) ||
//                request.OrderBy == "-1" ||
//                request.OrderBy == "string")
//            {
//                return " ORDER BY SubLedger";  // default — matches legacy BLL
//            }

//            return request.OrderBy.Trim().ToLower() switch
//            {
//                "ledgername" => " ORDER BY SubLedger",
//                "debitamount" => " ORDER BY DebitAmount  DESC",
//                "crediamount" => " ORDER BY CreditAmount DESC",
//                "balance" => " ORDER BY Balance DESC",
//                _ => " ORDER BY SubLedger"
//            };
//        }

//        // --------------------------------------------------------------
//        // @SqlFilterExpType
//        // SP accepts: Cash | Bank | CashBank | NonCash | anything else = All
//        // --------------------------------------------------------------
//        private string BuildSqlFilterExpType(AccountStatementRequest request)
//        {
//            if (string.IsNullOrEmpty(request.TransactionType) ||
//                request.TransactionType == "string")
//                return "All";

//            return request.TransactionType; // SP handles the logic internally
//        }

//        // --------------------------------------------------------------
//        // @SqlFilterExpToday  — period filter for opening/closing SP
//        // v.VoucherOn between fromDate and toDate
//        // --------------------------------------------------------------
//        private string BuildSqlFilterExpToday(AccountStatementRequest request)
//        {
//            var filter = string.Empty;

//            if (!string.IsNullOrEmpty(request.FromDate) &&
//                !string.IsNullOrEmpty(request.ToDate) &&
//                request.FromDate != "-1" &&
//                request.ToDate != "-1")
//            {
//                filter += $" AND v.VoucherOn >= '{request.FromDate}'" +
//                          $" AND v.VoucherOn <= '{request.ToDate}'";
//            }

//            if (!string.IsNullOrEmpty(request.BranchSelected) &&
//                request.BranchSelected != "-1" &&
//                request.BranchSelected != "string")
//            {
//                filter += $" AND v.UsmOfficeId IN ({request.BranchSelected})";
//            }

//            return filter;
//        }

//        // --------------------------------------------------------------
//        // @SqlFilterExpPrevious — all transactions BEFORE fromDate
//        // Used for opening balance calculation
//        // --------------------------------------------------------------
//        private string BuildSqlFilterExpPrevious(AccountStatementRequest request)
//        {
//            var filter = string.Empty;

//            if (!string.IsNullOrEmpty(request.FromDate) &&
//                request.FromDate != "-1")
//            {
//                filter += $" AND v.VoucherOn < '{request.FromDate}'";
//            }

//            if (!string.IsNullOrEmpty(request.BranchSelected) &&
//                request.BranchSelected != "-1" &&
//                request.BranchSelected != "string")
//            {
//                filter += $" AND v.UsmOfficeId IN ({request.BranchSelected})";
//            }

//            return filter;
//        }

//        // -- Main account statement ------------------------------------
//        public async Task<List<AccountStatementModelResponse>>
//            GetAccountStatementTypeAsync(AccountStatementRequest request)
//        {
//            var sqlFilterExp = await BuildSqlFilterExp(request);
//            var sqlFilterExpOrderBy = BuildSqlFilterExpOrderBy(request);
//            var sqlFilterExpType = BuildSqlFilterExpType(request);

//            var connectionString = _context.Database.GetConnectionString();
//            await using var connection = new SqlConnection(connectionString);

//            var parameters = new DynamicParameters();
//            parameters.Add("@SqlFilterExp", sqlFilterExp);
//            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);
//            parameters.Add("@SqlFilterExpType", sqlFilterExpType);

//            var result = await connection.QueryAsync<AccountStatementModelResponse>(
//                "sp_6_56_GetAccountStatementType",
//                parameters,
//                commandType: CommandType.StoredProcedure,
//                commandTimeout: 120
//            );

//            return result.ToList();
//        }

//        // -- Cash & Bank balance (opening / closing) -------------------
//        public async Task<List<CashBankBalanceModelResponse>>
//            GetCashAndBankBalanceOpeningClosingAsync(AccountStatementRequest request)
//        {
//            var sqlFilterExpToday = BuildSqlFilterExpToday(request);
//            var sqlFilterExpPrevious = BuildSqlFilterExpPrevious(request);

//            var connectionString = _context.Database.GetConnectionString();
//            await using var connection = new SqlConnection(connectionString);

//            var parameters = new DynamicParameters();
//            parameters.Add("@SqlFilterExpToday", sqlFilterExpToday);
//            parameters.Add("@SqlFilterExpPrevious", sqlFilterExpPrevious);

//            var result = await connection.QueryAsync<CashBankBalanceModelResponse>(
//                "sp_6_56_GetCashAndBankBalanceBankOpeningClosing",
//                parameters,
//                commandType: CommandType.StoredProcedure,
//                commandTimeout: 120
//            );

//            return result.ToList();
//        }
//    }
//}




using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.Account.AccountingReport;
using NexgenCosysReport.Inteface.ServiceInterface.Account.AccountingReport;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using System.Data;

namespace NexgenCosysReport.Repository.Account.AccountingReport
{
    public class AccountStatementRepository : IAccountStatement
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;

        // The controller runs both queries in parallel. This keeps the date
        // converter from being called concurrently (unsafe if it uses DbContext).
        private readonly SemaphoreSlim _dateLock = new(1, 1);

        public AccountStatementRepository(AppDbContext context, IDateConverterService dateConverter)
        {
            _context = context;
            _dateConverter = dateConverter;
        }

        // --------------------------------------------------------------
        // BS -> AD conversion, shared by every date filter.
        // Returns null when no date range was requested (legacy "-1").
        // --------------------------------------------------------------
        private async Task<(string From, string To)?> GetAdDateRangeAsync(AccountStatementRequest request)
        {
            if (string.IsNullOrEmpty(request.FromDate) || request.FromDate == "-1" ||
                string.IsNullOrEmpty(request.ToDate) || request.ToDate == "-1")
            {
                return null;
            }

            await _dateLock.WaitAsync();
            try
            {
                string fromAd = await _dateConverter.BsToAdStringAsync(request.FromDate);
                string toAd = await _dateConverter.BsToAdStringAsync(request.ToDate);

                // Never drop the date filter silently: that returns wrong balances.
                if (string.IsNullOrEmpty(fromAd) || string.IsNullOrEmpty(toAd))
                {
                    throw new ArgumentException(
                        $"Unable to convert BS date range '{request.FromDate}' - '{request.ToDate}' to AD.");
                }

                return (fromAd, toAd);
            }
            finally
            {
                _dateLock.Release();
            }
        }

        // --------------------------------------------------------------
        // Branch filter. IDs are parsed as numbers because the value is
        // concatenated into dynamic SQL inside the stored procedure.
        // --------------------------------------------------------------
        private static string BuildBranchFilter(AccountStatementRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.BranchSelected) ||
                request.BranchSelected == "-1" ||
                request.BranchSelected == "string")
            {
                return string.Empty;
            }

            var parts = request.BranchSelected.Split(
                ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var ids = new List<long>();
            foreach (var part in parts)
            {
                if (!long.TryParse(part, out var id))
                    throw new ArgumentException($"Invalid branch id: '{part}'");

                ids.Add(id);
            }

            if (ids.Count == 0)
                throw new ArgumentException("No valid branch id supplied.");

            return $" AND v.UsmOfficeId IN ({string.Join(",", ids)})";
        }

        // --------------------------------------------------------------
        // @SqlFilterExp
        // Appended inside SP WHERE vp.IsActive=1 + @SqlFilterExp
        // Uses v.VoucherOn (NOT v.VoucherDate)
        // --------------------------------------------------------------
        private async Task<string> BuildSqlFilterExpAsync(AccountStatementRequest request)
        {
            var filter = string.Empty;
            var range = await GetAdDateRangeAsync(request);

            if (range is { } r)
                filter += $" AND v.VoucherOn >= '{r.From}' AND v.VoucherOn <= '{r.To}'";

            return filter + BuildBranchFilter(request);
        }

        // --------------------------------------------------------------
        // @SqlFilterExpOrderBy
        // Accepts "DebitAmount" as well as the legacy "Debit Amount"
        // --------------------------------------------------------------
        private static string BuildSqlFilterExpOrderBy(AccountStatementRequest request)
        {
            var orderBy = request.OrderBy?.Replace(" ", string.Empty).ToLowerInvariant();

            return orderBy switch
            {
                "ledgername" => " ORDER BY SubLedger",
                "debitamount" => " ORDER BY DebitAmount DESC",
                "creditamount" => " ORDER BY CreditAmount DESC",
                "balance" => " ORDER BY Balance DESC",
                _ => " ORDER BY SubLedger"  // default, matches legacy BLL
            };
        }

        // --------------------------------------------------------------
        // @SqlFilterExpType
        // SP accepts: Cash | Bank | CashBank | NonCash | anything else = All
        // --------------------------------------------------------------
        private static string BuildSqlFilterExpType(AccountStatementRequest request)
        {
            if (string.IsNullOrEmpty(request.TransactionType) ||
                request.TransactionType == "string")
                return "All";

            return request.TransactionType; // SP handles the logic internally
        }

        // --------------------------------------------------------------
        // @SqlFilterExpToday    : fromDate <= VoucherOn <= toDate (AD)
        // @SqlFilterExpPrevious : VoucherOn < fromDate (AD), opening balance
        // Mirrors legacy GetCashAndBankBalanceOpeningClosing
        // --------------------------------------------------------------
        private async Task<(string Today, string Previous)> BuildBalanceFiltersAsync(
            AccountStatementRequest request)
        {
            var today = string.Empty;
            var previous = string.Empty;
            var range = await GetAdDateRangeAsync(request);

            if (range is { } r)
            {
                today += $" AND v.VoucherOn >= '{r.From}' AND v.VoucherOn <= '{r.To}'";
                previous += $" AND v.VoucherOn < '{r.From}'";
            }

            var branchFilter = BuildBranchFilter(request);

            return (today + branchFilter, previous + branchFilter);
        }

        // -- Main account statement ------------------------------------
        public async Task<List<AccountStatementModelResponse>>
            GetAccountStatementTypeAsync(AccountStatementRequest request)
        {
            var sqlFilterExp = await BuildSqlFilterExpAsync(request);
            var sqlFilterExpOrderBy = BuildSqlFilterExpOrderBy(request);
            var sqlFilterExpType = BuildSqlFilterExpType(request);

            var connectionString = _context.Database.GetConnectionString();
            await using var connection = new SqlConnection(connectionString);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExp", sqlFilterExp);
            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);
            parameters.Add("@SqlFilterExpType", sqlFilterExpType);

            var result = await connection.QueryAsync<AccountStatementModelResponse>(
                "sp_6_56_GetAccountStatementType",
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 120
            );

            return result.ToList();
        }

        // -- Cash & Bank balance (opening / closing) -------------------
        public async Task<List<CashBankBalanceModelResponse>>
            GetCashAndBankBalanceOpeningClosingAsync(AccountStatementRequest request)
        {
            var (sqlFilterExpToday, sqlFilterExpPrevious) = await BuildBalanceFiltersAsync(request);

            var connectionString = _context.Database.GetConnectionString();
            await using var connection = new SqlConnection(connectionString);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExpToday", sqlFilterExpToday);
            parameters.Add("@SqlFilterExpPrevious", sqlFilterExpPrevious);

            var result = await connection.QueryAsync<CashBankBalanceModelResponse>(
                "sp_6_56_GetCashAndBankBalanceBankOpeningClosing",
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 120
            );

            return result.ToList();
        }
    }
}


