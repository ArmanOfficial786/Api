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
    /// <summary>Member Summary report (webform: MemberSummaryReport.aspx.cs / btnViewReport_Click).</summary>
    public class MemberSummaryRepository : IMemberSummary
    {
        private const string SqlDateFormat = "MM/dd/yyyy";
        private const string StoredProcedureName = "sp_5_43_GetMemberSummaryReport";

        private static readonly Regex IdList = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);
        private static readonly Regex SingleId = new(@"^\d+$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<MemberSummaryRepository> _logger;

        public MemberSummaryRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<MemberSummaryRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<MemberSummaryData> GetMemberSummaryReport(MemberSummaryRequest request)
        {
            await using var connection = new SqlConnection(_context.Database.GetConnectionString());
            await connection.OpenAsync();

            // webform: cComCalender.NepaliToEnglish(tillDate) in the application date format
            var tillDate = string.Empty;
            if (!string.IsNullOrWhiteSpace(request.TillDate) && request.TillDate != "-1")
            {
                var tillDateAd = await _dateConverter.NepaliToEnglishAsync(request.TillDate.Trim().Replace('-', '/'));
                tillDate = tillDateAd.ToString(SqlDateFormat, CultureInfo.InvariantCulture);
            }

            // webform: always the explicit list of selected offices ("Same Company Name" only changes the header)
            var branchFilter = await ResolveBranchIds(connection, request.BranchIds);
            var collectionCenterFilter = NormalizeIds(request.CollectionCenterId, "collection center", allowList: true);
            var memberGroupFilter = NormalizeIds(request.MemberGroupId, "member group", allowList: false);

            _logger.LogInformation(
                "MemberSummary SP params -> TillDate: {TillDate}, Offices: {Offices}, Center: {Center}, Group: {Group}",
                tillDate, branchFilter, collectionCenterFilter, memberGroupFilter);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExpTillDate", tillDate);
            parameters.Add("@SqlFilterExpOfficeId", branchFilter);
            parameters.Add("@SqlFilterExpCenterId", collectionCenterFilter);
            parameters.Add("@SqlFilterExpGroupId", memberGroupFilter);
            parameters.Add("@SqlFilterExpOrderBy", string.Empty);   // sorted in memory by ReportSorter

            var rawRows = await connection.QueryAsync(
                StoredProcedureName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 180);

            var rows = new List<MemberSummaryRowDto>();
            var savingTotals = new Dictionary<string, decimal>
            {
                { "NormalSaving", 0m },
                { "RecurringSaving", 0m },
                { "FixedSaving", 0m },
                { "TermSaving", 0m },
                { "DoubleDeposit", 0m },
                { "RegularSaving", 0m }
            };

            decimal totalShare = 0m;
            decimal totalSaving = 0m;
            decimal totalLoan = 0m;

            foreach (var rawRow in rawRows)
            {
                var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in (IDictionary<string, object>)rawRow)
                    values[pair.Key] = pair.Value is DBNull ? null : pair.Value;

                // SP columns: MemberId, MemberName, Address, ContactNo, ShareAmt, SNormal, SRecurring, SFixed,
                //             STerm, SDouble, SRegular, STotal, LoanAmt, CenterName, GroupName, CenterCode, GroupCode
                var row = new MemberSummaryRowDto
                {
                    MemberId = GetString(values, "MemberId"),
                    MemberName = GetString(values, "MemberName"),
                    Address = GetString(values, "Address"),
                    PhoneNumber = GetString(values, "ContactNo"),
                    CollectionCenter = GetString(values, "CenterName"),
                    MemberGroup = GetString(values, "GroupName"),
                    ShareAmount = GetDecimal(values, "ShareAmt"),
                    NormalSaving = GetDecimal(values, "SNormal"),
                    RecurringSaving = GetDecimal(values, "SRecurring"),
                    FixedSaving = GetDecimal(values, "SFixed"),
                    TermSaving = GetDecimal(values, "STerm"),
                    DoubleDeposit = GetDecimal(values, "SDouble"),
                    RegularSaving = GetDecimal(values, "SRegular"),
                    TotalSaving = GetDecimal(values, "STotal"),
                    LoanAmount = GetDecimal(values, "LoanAmt")
                };
                rows.Add(row);

                totalShare += row.ShareAmount;
                totalSaving += row.TotalSaving;
                totalLoan += row.LoanAmount;

                savingTotals["NormalSaving"] += row.NormalSaving;
                savingTotals["RecurringSaving"] += row.RecurringSaving;
                savingTotals["FixedSaving"] += row.FixedSaving;
                savingTotals["TermSaving"] += row.TermSaving;
                savingTotals["DoubleDeposit"] += row.DoubleDeposit;
                savingTotals["RegularSaving"] += row.RegularSaving;
            }

            _logger.LogInformation("MemberSummaryReport returned {Count} rows", rows.Count);

            return new MemberSummaryData
            {
                Rows = rows,
                TotalRecords = rows.Count,
                TotalShareAmount = totalShare,
                TotalSaving = totalSaving,
                TotalLoan = totalLoan,
                GrandTotal = totalShare + totalSaving + totalLoan,
                SavingTypeTotals = savingTotals
            };
        }

        // The SP builds the loan section with "UsmOfficeId in (<list>)", so "-1" would give zero loans.
        // The frontend should send the explicit list; "-1" or empty falls back to all offices.
        private static async Task<string> ResolveBranchIds(SqlConnection connection, string? branchIds)
        {
            var branches = (branchIds ?? string.Empty).Replace(" ", "");

            if (branches.Length > 0 && branches != "-1")
            {
                if (!IdList.IsMatch(branches))
                    throw new ArgumentException("Invalid branch selection.");
                return branches;
            }

            var officeIds = await connection.QueryAsync<long>("SELECT UsmOfficeId FROM UsmOffice");
            var allOffices = string.Join(",", officeIds);
            if (allOffices.Length == 0)
                throw new ArgumentException("Please select Branch Name");

            return allOffices;
        }

        // the SP concatenates these into dynamic SQL, so only digits are allowed
        private static string NormalizeIds(string? value, string description, bool allowList)
        {
            var ids = (value ?? string.Empty).Replace(" ", "");
            if (ids.Length == 0 || ids == "-1" || ids == "0")
                return "-1";

            var valid = allowList ? IdList.IsMatch(ids) : SingleId.IsMatch(ids);
            if (!valid)
                throw new ArgumentException($"Invalid {description}.");

            return ids;
        }

        private static string? GetString(IDictionary<string, object?> values, string key) =>
            values.TryGetValue(key, out var value) ? value?.ToString() : null;

        private static decimal GetDecimal(IDictionary<string, object?> values, string key) =>
            values.TryGetValue(key, out var value) && value != null ? Convert.ToDecimal(value) : 0m;
    }
}