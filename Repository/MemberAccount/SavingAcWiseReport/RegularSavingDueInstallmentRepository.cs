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
    /// <summary>Regular/Term Deposit Due Installment report (webform: RegularSavingDueInstallmentReport.aspx.cs / btnViewReport_Click).</summary>
    public class RegularSavingDueInstallmentRepository : IRegularSavingDueInstallment
    {
        private const string SqlDateFormat = "MM/dd/yyyy";
        private const string WithInterestProcedure = "sp_5_43_GetRegularSavingDueInstallment";
        private const string WithoutInterestProcedure = "sp_5_43_GetRegularSavingDueInstallmentWithOutInterest";

        private static readonly Regex IdList = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);
        private static readonly Regex AmountText = new(@"^\d*\.?\d*$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<RegularSavingDueInstallmentRepository> _logger;

        public RegularSavingDueInstallmentRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<RegularSavingDueInstallmentRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<List<RegularSavingDueInstallmentResponse>> GetRegularSavingDueInstallmentAsync(
            RegularSavingDueInstallmentRequest request)
        {
            // webform: the office list is always explicit ("1,2,3"), never "-1"
            var branches = (request.BranchSelected ?? string.Empty).Replace(" ", "");
            if (!IdList.IsMatch(branches))
                throw new ArgumentException("Please select Branch Name");

            // webform: the amount box only accepts digits and '.'
            var installmentAmount = (request.InstallmentAmount ?? string.Empty).Trim();
            if (!AmountText.IsMatch(installmentAmount))
                throw new ArgumentException("Installment Amount must be a number.");

            if (string.IsNullOrWhiteSpace(request.TillDate) || request.TillDate == "-1")
                throw new ArgumentException("Please select Till Date");

            // BS date may arrive as 2083-05-25 or 2083/05/25
            var tillDateAd = await _dateConverter.NepaliToEnglishAsync(request.TillDate.Trim().Replace('-', '/'));
            var tillDate = tillDateAd.ToString(SqlDateFormat, CultureInfo.InvariantCulture);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExpTill", tillDate);
            parameters.Add("@SqlFilterExpOffice", branches);
            parameters.Add("@SqlFilterExpOrderBy", BuildOrderBy(request.OrderBy));
            parameters.Add("@depositTypeId", request.DepositTypeId);
            parameters.Add("@collectorId", request.CollectorId);
            parameters.Add("@SycDepositMethodTypeId", request.DepositMethodTypeId);
            parameters.Add("@TermDepositInstallmentAmount", installmentAmount);

            var procedureName = request.IncludeInterest ? WithInterestProcedure : WithoutInterestProcedure;

            _logger.LogInformation(
                "{Procedure}: till {Till}, offices {Offices}, depositType {DepositType}, method {Method}, collector {Collector}, amount '{Amount}', order [{Order}]",
                procedureName, tillDate, branches, request.DepositTypeId, request.DepositMethodTypeId,
                request.CollectorId, installmentAmount, request.OrderBy);

            await using var connection = new SqlConnection(_context.Database.GetConnectionString());

            var rows = await connection.QueryAsync<RegularSavingDueInstallmentResponse>(
                procedureName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 180);

            return rows.AsList();
        }

        // webform: CMemberAccountManagementReports.GetRegularDueInstallment[WithOutInterest]
        private static string BuildOrderBy(string? orderBy)
        {
            var key = (orderBy ?? string.Empty).Replace(" ", "").ToLowerInvariant();

            return key switch
            {
                "membername" => " order by MemberName ",
                "memberid" => " order by substring(MemberId, 1,(len(MemberId)-charindex('-', MemberId))-1), MemberId  ",
                "accountno" => " order by substring(AccountNo, 1,(len(AccountNo)-charindex('-', AccountNo))-1), AccountNo",
                "installmenttype" => " order by InstallmentType ",
                "installmentamount" => " order by InstallmentAmount DESC",
                "count" => " order by InstallmentCount DESC",
                "totaldueamount" => " order by TotalAmount DESC",
                _ => string.Empty
            };
        }
    }
}