using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using System.Data;
using System.Globalization;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    public class MemberAccountDetailRepository : IMemberAccountDetail
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<MemberAccountDetailRepository> _logger;

        // the SP joins members, accounts and transactions with text filters, so it can run well past the 30 s default
        private const int ReportCommandTimeoutSeconds = 180;
        private const string NoFilter = "-1";

        public MemberAccountDetailRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<MemberAccountDetailRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<MemberAccountDetailData> GetMemberAccountDetailReport(
            MemberAccountDetailRequest request,
            CancellationToken ct = default)
        {
            // webform rules: a till date and at least one real branch are required
            if (string.IsNullOrWhiteSpace(request.TillDate) || request.TillDate == NoFilter)
                throw new ArgumentException("Till Date is required");

            var branchIds = RealBranchIds(request.BranchIds);
            if (branchIds.Count == 0)
                throw new ArgumentException("Please select Branch Name");

            using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync(ct);

            // --- till date (same text format as the webform's AppDateFormat) ---
            DateTime tillDateAd;
            try
            {
                tillDateAd = await _dateConverter.NepaliToEnglishAsync(request.TillDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Date conversion failed for TillDate: {TillDate}", request.TillDate);
                throw new ArgumentException("Invalid Till Date");
            }
            var tillDateStr = tillDateAd.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

            // --- member: webform looks the typed Member Id up (GetByMemMemberId, no active-only condition) ---
            long memberRegistrationId = request.MemberRegistrationId is > 0 ? request.MemberRegistrationId.Value : -1;
            if (memberRegistrationId == -1 && !string.IsNullOrWhiteSpace(request.MemberId))
            {
                var found = await connection.QueryFirstOrDefaultAsync<long?>(
                    "SELECT MemMemberRegistrationId FROM MemMemberRegistration WHERE MemberId = @MemberId",
                    new { MemberId = request.MemberId.Trim() });

                if (!found.HasValue)
                    throw new ArgumentException("Please Enter Correct Member ID");

                memberRegistrationId = found.Value;
            }

            // --- filters: every id is parsed to a number first (they are pasted into the SP's SQL text) ---
            var depositTypeId = ParseId(request.DepositTypeId);
            var collectorId = ParseId(request.CollectorId);
            var collectionCenterId = ParseId(request.CollectionCenterId);
            var memberGroupId = ParseId(request.MemberGroupId);

            // the selected branches are always applied ("Same Company Name" only changes the printed header)
            string branchFilter = $" And a.UsmOfficeId in ({string.Join(",", branchIds)})";

            string memberFilter = memberRegistrationId != -1
                ? $" And m.MemMemberRegistrationId = {memberRegistrationId}" : string.Empty;
            string depositTypeFilter = depositTypeId.HasValue
                ? $" And a.SycDepositTypeId = {depositTypeId.Value}" : string.Empty;
            string collectorFilter = collectorId.HasValue
                ? $" And a.HurCollectorId = {collectorId.Value}" : string.Empty;
            string memberGroupFilter = memberGroupId.HasValue
                ? $" And m.SycMemberGroupId = {memberGroupId.Value}" : string.Empty;
            string collectionCenterFilter = collectionCenterId.HasValue
                ? $" And mg.SycCollectionCenterId = {collectionCenterId.Value}" : string.Empty;

            string dateFilter = $" And t.TransactionOn <= '{tillDateStr}' ";

            // --- status: exactly the webform's GetMemberAccountDetail ---
            // 1 = Opened (1,4); 2 = Closed (2); 3 = With Balance; anything else is NOT filtered.
            // That includes 4 = Suspended and 5 = Disable: the webform has no case for them, so they show every account.
            string statusFilter = request.Status switch
            {
                1 => " WHERE MamAccountStatusId IN (1,4) ",
                2 => " WHERE MamAccountStatusId IN (2) ",
                3 => " WHERE Balance > 0 ",
                // 4 => " WHERE MamAccountStatusId IN (4) ",   // uncomment these two lines if Suspended and Disable
                // 5 => " WHERE MamAccountStatusId IN (5) ",   // should really filter (the webform does not)
                _ => " "
            };

            string common = branchFilter + depositTypeFilter + memberFilter + collectorFilter
                            + memberGroupFilter + collectionCenterFilter;

            string sqlFilterExpa = common;                     // accounts
            string sqlFilterExpt = common + dateFilter;        // transactions up to the till date
            string sqlFilterExpOrderBy = statusFilter;         // the sort is done in memory by ReportSorter

            _logger.LogInformation(
                "MemberAccountDetail SP -> A:[{A}] T:[{T}] O:[{O}]",
                sqlFilterExpa, sqlFilterExpt, sqlFilterExpOrderBy);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExpa", sqlFilterExpa);
            parameters.Add("@SqlFilterExpt", sqlFilterExpt);
            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);

            var command = new CommandDefinition(
                "sp_5_43_GetMemberAccountDetails",
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: ReportCommandTimeoutSeconds,
                cancellationToken: ct);

            try
            {
                var rawRows = await connection.QueryAsync(command);

                var list = new List<MemberAccountDetailRowDto>();
                foreach (var r in rawRows)
                {
                    var dict = (IDictionary<string, object>)r;

                    // the first column name that exists wins (SP versions name a few columns differently)
                    list.Add(new MemberAccountDetailRowDto
                    {
                        MemberId = GetString(dict, "MemberId"),
                        MemberName = GetString(dict, "Name", "MemberName"),
                        PermanentAddress = GetString(dict, "PermaAddress", "PermanentAddress"),
                        TemporaryAddress = GetString(dict, "TempAddress", "TemporaryAddress"),
                        ContactNo = GetString(dict, "ContactNo"),
                        BirthOnBS = GetString(dict, "DOB", "BirthOnBS"),
                        CitizenshipNo = GetString(dict, "CznNo", "CitizenshipNo"),
                        FatherName = GetString(dict, "Father", "FatherName"),
                        MotherName = GetString(dict, "Mother", "MotherName"),
                        SpouseName = GetString(dict, "Spouse", "SpouseName"),
                        RegisteredOn = GetString(dict, "RegistrationOnBS", "RegisteredOn"),
                        SavingAccountType = GetString(dict, "SavingType", "DepositTypeName"),
                        AccountNo = GetString(dict, "AccountNo"),
                        AccountOpenOn = GetString(dict, "AccountOpenDate", "AccountOpenOnBs"),
                        MatureDate = GetString(dict, "MaturityDate", "MaturityOnBs"),
                        InterestTransferType = GetString(dict, "InterestTransferType"),
                        InterestRate = GetDecimal(dict, "InterestRate"),
                        TaxRate = GetDecimal(dict, "TaxRate"),
                        InterestTransferAccount = GetString(dict, "InterestTransferAcc", "InterestTransferAccount"),
                        FreezeAmount = GetDecimal(dict, "FreezeAmount"),
                        GuaranteeAmount = GetDecimal(dict, "GuaranteeAmount"),
                        InstallmentAmount = GetDecimal(dict, "TermDepositInstallmentAmount", "InstallmentAmount"),
                        InstallmentType = GetString(dict, "InstallmentType"),
                        DueCount = GetInt(dict, "DueCount"),
                        Deposit = GetDecimal(dict, "Deposit"),
                        Withdraw = GetDecimal(dict, "Withdraw"),
                        Balance = GetDecimal(dict, "Balance"),
                        CollectionCenter = GetString(dict, "CenterName", "CollectionCenter"),
                        MemberGroup = GetString(dict, "GroupName", "MemberGroup"),
                        CollectorName = GetString(dict, "CollectorName"),
                        StatusId = GetInt(dict, "MamAccountStatusId"),
                        StatusName = GetString(dict, "StatusName")
                    });
                }

                _logger.LogInformation("MemberAccountDetail returned {Count} rows", list.Count);

                return new MemberAccountDetailData
                {
                    Rows = list,
                    TotalRecords = list.Count,
                    TotalDeposit = list.Sum(x => x.Deposit ?? 0m),
                    TotalWithdraw = list.Sum(x => x.Withdraw ?? 0m),
                    TotalBalance = list.Sum(x => x.Balance ?? 0m)
                };
            }
            catch (SqlException ex) when (ex.Number == -2 || ex.Message.Contains("Timeout"))
            {
                _logger.LogError(ex,
                    "MemberAccountDetail timed out after {Timeout}s. A:[{A}] T:[{T}]",
                    ReportCommandTimeoutSeconds, sqlFilterExpa, sqlFilterExpt);
                throw new TimeoutException(
                    $"The Member Account Detail report timed out after {ReportCommandTimeoutSeconds}s.", ex);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL error in MemberAccountDetail. {@Parameters}", parameters);
                throw new Exception($"Database error: {ex.Message}", ex);
            }
        }

        // ── helpers ──

        // real branch ids only: "-1" (All), blanks and anything that is not a number are dropped
        private static List<long> RealBranchIds(string? value) =>
            (value ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => long.TryParse(part, out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

        // "", "0", "-1" and anything that is not a positive number -> no filter
        private static long? ParseId(string? value) =>
            long.TryParse(value?.Trim(), out var id) && id > 0 ? id : null;

        private static object? GetValue(IDictionary<string, object> dict, string key) =>
            dict.TryGetValue(key, out var v) && v != null && v != DBNull.Value ? v : null;

        private static string? GetString(IDictionary<string, object> dict, params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = GetValue(dict, key);
                if (value != null) return value.ToString();
            }
            return null;
        }

        private static decimal? GetDecimal(IDictionary<string, object> dict, params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = GetValue(dict, key);
                if (value == null) continue;
                try { return Convert.ToDecimal(value, CultureInfo.InvariantCulture); } catch { return null; }
            }
            return null;
        }

        private static int? GetInt(IDictionary<string, object> dict, params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = GetValue(dict, key);
                if (value == null) continue;
                try { return Convert.ToInt32(value, CultureInfo.InvariantCulture); } catch { return null; }
            }
            return null;
        }
    }
}