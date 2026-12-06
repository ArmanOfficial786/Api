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
//    public class SavingAcWiseBalanceRepository : ISavingAcWiseBalance
//    {
//        private const string SpName = "sp_5_43_GetSavingACWiseBalance";
//        private static readonly Regex IdList = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

//        private readonly AppDbContext _context;
//        private readonly IDateConverterService _dateConverter;

//        public SavingAcWiseBalanceRepository(AppDbContext context, IDateConverterService dateConverter)
//        {
//            _context = context;
//            _dateConverter = dateConverter;
//        }

//        public async Task<List<SavingAcWiseBalanceResponse>> GetSavingAcWiseBalanceAsync(
//            SavingAcWiseBalanceRequest request)
//        {
//            var accountFilter = BuildAccountFilter(request);
//            var transactionFilter = accountFilter + await BuildTillDateFilter(request.TillDate);

//            var parameters = new DynamicParameters();
//            parameters.Add("@SqlFilterExpa", accountFilter);
//            parameters.Add("@SqlFilterExpt", transactionFilter);
//            parameters.Add("@SqlFilterExpOrderBy", BuildOrderByFilter(request));

//            await using var connection = new SqlConnection(_context.Database.GetConnectionString());

//            var result = await connection.QueryAsync<SavingAcWiseBalanceResponse>(
//                SpName,
//                parameters,
//                commandType: CommandType.StoredProcedure,
//                commandTimeout: 180);

//            return result.AsList();
//        }

//        private static string BuildAccountFilter(SavingAcWiseBalanceRequest request)
//        {
//            var filter = string.Empty;

//            if (request.DepositId > 0)
//                filter += $" And a.SycDepositTypeId = {request.DepositId}";

//            if (request.CollectorId > 0)
//                filter += $" And a.HurCollectorId = {request.CollectorId}";

//            var branches = (request.BranchSelected ?? string.Empty).Replace(" ", "");
//            if (branches != "-1")
//            {
//                if (!IdList.IsMatch(branches))
//                    throw new ArgumentException("Invalid branch selection.");

//                filter += $" And a.UsmOfficeId in ({branches})";
//            }

//            if (request.MemberGroupId > 0)
//                filter += $" And m.SycMemberGroupId = {request.MemberGroupId}";

//            if (request.CollectionCenterId > 0)
//                filter += $" And mg.SycCollectionCenterId in ({request.CollectionCenterId})";

//            return filter;
//        }

//        private async Task<string> BuildTillDateFilter(string? tillDate)
//        {
//            if (string.IsNullOrWhiteSpace(tillDate) || tillDate == "-1")
//                return string.Empty;

//            var tillDateAd = await _dateConverter.BsToAdStringAsync(tillDate);
//            if (string.IsNullOrEmpty(tillDateAd))
//                throw new ArgumentException("Invalid till date.");

//            return $" And t.TransactionOn <= '{tillDateAd}' ";
//        }

//        private static string BuildOrderByFilter(SavingAcWiseBalanceRequest request)
//        {
//            var status = request.Status switch
//            {
//                "1" => "WHERE MamAccountStatusId IN (1,4,5) ",
//                "2" => "WHERE MamAccountStatusId IN (2) ",
//                "3" => "WHERE Balance > 0 ",
//                "4" => "WHERE MamAccountStatusId IN (4) ",
//                "5" => "WHERE MamAccountStatusId IN (5) ",
//                _ => "WHERE MamAccountStatusId IN (1,2,4,5) "
//            };

//            var key = (request.OrderBy ?? string.Empty).Replace(" ", "").ToLowerInvariant();

//            var orderBy = key switch
//            {
//                "membername" => "ORDER BY MemberName",
//                "memberid" => "ORDER BY substring(MemberId, 1,(len(MemberId)-charindex('-', MemberId))-1), MemberId",
//                "accountno" => "ORDER BY substring(AccountNo, 1,(len(AccountNo)-charindex('-', AccountNo))-1), AccountNo",
//                "interestrate" => "ORDER BY InterestRate DESC",
//                "deposit" => "ORDER BY Deposit DESC",
//                "withdrawl" or "withdraw" => "ORDER BY Withdraw DESC",
//                "balance" => "ORDER BY Balance DESC",
//                _ => string.Empty
//            };

//            return status + orderBy;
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
using System.Globalization;
using System.Text.RegularExpressions;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    public class SavingAcWiseBalanceRepository : ISavingAcWiseBalance
    {
        private const string StoredProcedureName = "sp_5_43_GetSavingACWiseBalance";
        private static readonly Regex IdList = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<SavingAcWiseBalanceRepository> _logger;

        public SavingAcWiseBalanceRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<SavingAcWiseBalanceRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<List<SavingAcWiseBalanceResponse>> GetSavingAcWiseBalanceAsync(
            SavingAcWiseBalanceRequest request)
        {
            var accountFilter = BuildAccountFilter(request);
            var transactionFilter = accountFilter + await BuildTillDateFilter(request.TillDate);
            var orderByFilter = BuildOrderByFilter(request);

            _logger.LogInformation(
                "SavingAcWiseBalance filters. Account: [{AccountFilter}] Transaction: [{TransactionFilter}] OrderBy: [{OrderBy}]",
                accountFilter, transactionFilter, orderByFilter);

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExpa", accountFilter);
            parameters.Add("@SqlFilterExpt", transactionFilter);
            parameters.Add("@SqlFilterExpOrderBy", orderByFilter);

            await using var connection = new SqlConnection(_context.Database.GetConnectionString());

            var result = await connection.QueryAsync<SavingAcWiseBalanceResponse>(
                StoredProcedureName,
                parameters,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 180);

            return result.AsList();
        }

        private static string BuildAccountFilter(SavingAcWiseBalanceRequest request)
        {
            var filter = string.Empty;

            if (request.DepositId > 0)
                filter += $" And a.SycDepositTypeId = {request.DepositId}";

            if (request.CollectorId > 0)
                filter += $" And a.HurCollectorId = {request.CollectorId}";

            var branches = (request.BranchSelected ?? string.Empty).Replace(" ", "");
            if (branches != "-1")
            {
                if (!IdList.IsMatch(branches))
                    throw new ArgumentException("Invalid branch selection.");

                filter += $" And a.UsmOfficeId in ({branches})";
            }

            if (request.MemberGroupId > 0)
                filter += $" And m.SycMemberGroupId = {request.MemberGroupId}";

            if (request.CollectionCenterId > 0)
                filter += $" And mg.SycCollectionCenterId in ({request.CollectionCenterId})";

            return filter;
        }

        // webform: cComCalender.NepaliToEnglish(tillDate) -> "And t.TransactionOn <= '<date>'"
        private async Task<string> BuildTillDateFilter(string? tillDate)
        {
            if (string.IsNullOrWhiteSpace(tillDate) || tillDate == "-1")
                return string.Empty;

            // BS date may arrive as 2083-05-25 or 2083/05/25
            var tillDateAd = await _dateConverter.NepaliToEnglishAsync(tillDate.Trim().Replace('-', '/'));

            // yyyyMMdd is read the same way by SQL Server whatever the language setting
            var tillDateText = tillDateAd.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

            return $" And t.TransactionOn <= '{tillDateText}' ";
        }

        private static string BuildOrderByFilter(SavingAcWiseBalanceRequest request)
        {
            var status = request.Status switch
            {
                "1" => "WHERE MamAccountStatusId IN (1,4,5) ",
                "2" => "WHERE MamAccountStatusId IN (2) ",
                "3" => "WHERE Balance > 0 ",
                "4" => "WHERE MamAccountStatusId IN (4) ",
                "5" => "WHERE MamAccountStatusId IN (5) ",
                _ => "WHERE MamAccountStatusId IN (1,2,4,5) "
            };

            var key = (request.OrderBy ?? string.Empty).Replace(" ", "").ToLowerInvariant();

            var orderBy = key switch
            {
                "membername" => "ORDER BY MemberName",
                "memberid" => "ORDER BY substring(MemberId, 1,(len(MemberId)-charindex('-', MemberId))-1), MemberId",
                "accountno" => "ORDER BY substring(AccountNo, 1,(len(AccountNo)-charindex('-', AccountNo))-1), AccountNo",
                "interestrate" => "ORDER BY InterestRate DESC",
                "deposit" => "ORDER BY Deposit DESC",
                "withdrawl" or "withdraw" => "ORDER BY Withdraw DESC",
                "balance" => "ORDER BY Balance DESC",
                _ => string.Empty
            };

            return status + orderBy;
        }
    }
}