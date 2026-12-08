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
    public class MemberAccountDetailNoRepository : IMemberAccDetailList
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<MemberAccountDetailNoRepository> _logger;

        private const string NoFilter = "-1";

        private static readonly Regex IdListPattern = new(@"^\d+(,\d+)*$", RegexOptions.Compiled);

        public MemberAccountDetailNoRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<MemberAccountDetailNoRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<MemberAccountDetailNoData> GetMemberAccountDetailNo(MemberAccountDetailNoRequest request)
        {
            var connectionString = _context.Database.GetConnectionString();
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sqlFilterExp = string.Empty;
            var sqlFilterExpTill = string.Empty;
            var sqlFilterExpOrderBy = " WHERE 1=1 ";

            var savingTypeId = ParseIdOrDefault(request.SavingTypeId);
            var loanTypeId = ParseIdOrDefault(request.LoanTypeId);
            var shareTypeId = ParseIdOrDefault(request.ShareTypeId);

            var branchFilter = NormalizeIdList(request.BranchIds);
            if (branchFilter != NoFilter)
            {
                sqlFilterExp += " And M.UsmOfficeId in (" + branchFilter + ")";
            }

            if (!string.IsNullOrEmpty(request.TillDate) && request.TillDate != NoFilter)
            {
                var tillDateAd = await _dateConverter.NepaliToEnglishAsync(request.TillDate);
                sqlFilterExpTill = tillDateAd.ToString("MM/dd/yyyy");
            }

            if (request.MemberType == 1)
            {
                if (request.IncludeSaving) sqlFilterExpOrderBy += " AND Saving > 0 ";
                if (request.IncludeShare) sqlFilterExpOrderBy += " AND Share > 0 ";
                if (request.IncludeLoan) sqlFilterExpOrderBy += " AND Loan > 0 ";
            }
            else if (request.MemberType == 2)
            {
                if (request.IncludeSaving) sqlFilterExpOrderBy += " AND Saving = 0 ";
                if (request.IncludeShare) sqlFilterExpOrderBy += " AND Share = 0 ";
                if (request.IncludeLoan) sqlFilterExpOrderBy += " AND Loan = 0 ";
            }

            var parameters = new DynamicParameters();
            parameters.Add("@SqlFilterExp", sqlFilterExp);
            parameters.Add("@SqlFilterExpTill", sqlFilterExpTill);
            parameters.Add("@SqlFilterExpOrderBy", sqlFilterExpOrderBy);
            parameters.Add("@SqlSavingTypeId", savingTypeId.ToString());
            parameters.Add("@SqlLoanTypeId", loanTypeId.ToString());
            parameters.Add("@SqlShareTypeId", shareTypeId.ToString());

            _logger.LogDebug(
                "MemberAccountDetailNo filters -> Exp: {Exp} | Till: {Till} | Where: {Where}",
                sqlFilterExp, sqlFilterExpTill, sqlFilterExpOrderBy);

            var rawRows = await connection.QueryAsync(
                "sp_5_43_GetMemberAccountDetailNoReport",
                parameters,
                commandType: CommandType.StoredProcedure);

            var list = new List<MemberAccountDetailNoRowDto>();
            foreach (var r in rawRows)
            {
                var dict = (IDictionary<string, object>)r;
                list.Add(new MemberAccountDetailNoRowDto
                {
                    MemberId = GetString(dict, "MemberId"),
                    Name = GetString(dict, "MemberName") ?? GetString(dict, "Name"),
                    Address = GetString(dict, "Address"),
                    ContactNo = GetString(dict, "ContactNo") ?? GetString(dict, "Mobile") ?? GetString(dict, "MobileNo"),
                    Saving = GetDecimal(dict, "Saving"),
                    Share = GetDecimal(dict, "Share"),
                    Loan = GetDecimal(dict, "Loan")
                });
            }

            return new MemberAccountDetailNoData
            {
                Rows = list,
                TotalRecords = list.Count,
                TotalSaving = list.Sum(x => x.Saving),
                TotalShare = list.Sum(x => x.Share),
                TotalLoan = list.Sum(x => x.Loan)
            };
        }

        private static string NormalizeIdList(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return NoFilter;
            var trimmed = value.Replace(" ", "");
            if (trimmed == "0" || trimmed == NoFilter) return NoFilter;
            if (!IdListPattern.IsMatch(trimmed))
                throw new ArgumentException("Invalid branch filter.");
            return trimmed;
        }

        private static string? GetString(IDictionary<string, object> dict, string key) =>
            dict.TryGetValue(key, out var val) && val != DBNull.Value ? val?.ToString() : null;

        private static decimal GetDecimal(IDictionary<string, object> dict, string key) =>
            dict.TryGetValue(key, out var val) && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;

        private static long ParseIdOrDefault(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return -1;
            return long.TryParse(value, out var id) ? id : -1;
        }
    }
}