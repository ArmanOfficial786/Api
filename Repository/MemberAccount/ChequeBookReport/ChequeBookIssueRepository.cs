using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.ChequeBookReport;
using System.Data;
using System.Text;

namespace NexgenCosysReport.Repository.MemberAccount.ChequeBookReport
{
    public class ChequeBookIssueRepository : IChequeBookIssueRepository
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<ChequeBookIssueRepository> _logger;

        public ChequeBookIssueRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<ChequeBookIssueRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<List<ChequeBookIssueRowDto>> GetReportDataAsync(
            ChequeBookIssueRequestDto request,
            CancellationToken ct = default)
        {
            try
            {
                using var connection = new SqlConnection(
                    _context.Database.GetConnectionString());

                await connection.OpenAsync(ct);

                var sqlFilterExp = new StringBuilder();

                // Member filter
                var memberId = (request.MemberId ?? "").Trim();

                if (memberId != "" && memberId != "-1" && memberId != "0")
                {
                    var memberRegistrationId = await connection.QueryFirstOrDefaultAsync<long?>(
                        new CommandDefinition(
                            @"SELECT MemMemberRegistrationId
                      FROM MemMemberRegistration
                      WHERE MemberId = @MemberId",
                            new { MemberId = memberId },
                            cancellationToken: ct));

                    if (!memberRegistrationId.HasValue)
                        throw new ArgumentException("Please enter correct Member Id");

                    sqlFilterExp.Append(
                        $" AND m.MemMemberRegistrationId = {memberRegistrationId.Value}");
                }

                // Date filter
                if (request.ReportView == "Date" &&
                    !string.IsNullOrEmpty(request.FromDateBs) &&
                    request.FromDateBs != "-1" &&
                    !string.IsNullOrEmpty(request.ToDateBs) &&
                    request.ToDateBs != "-1")
                {
                    var fromDate = await _dateConverter.NepaliToEnglishAsync(request.FromDateBs);
                    var toDate = await _dateConverter.NepaliToEnglishAsync(request.ToDateBs);

                    sqlFilterExp.Append(
                         $" AND c.ChequeIssueOn >= '{fromDate:yyyyMMdd}'" +
                         $" AND c.ChequeIssueOn <  '{toDate.AddDays(1):yyyyMMdd}'");
                }

                // Branch filter
                if (!string.IsNullOrWhiteSpace(request.BranchIds) &&
                    request.BranchIds != "-1")
                {
                    sqlFilterExp.Append(
                        $" AND c.UsmOfficeId IN ({request.BranchIds})");
                }

                // Order by
                sqlFilterExp.Append(string.Empty);
                //sqlFilterExp.Add("@SqlFilterExpOrder", string.Empty);

                var parameters = new DynamicParameters();
                parameters.Add("@SqlFilterExp", sqlFilterExp.ToString(), DbType.String, size: -1);

                var rows = await connection.QueryAsync<ChequeBookIssueRowDto>(
                    new CommandDefinition(
                        "sp_5_43_GetChequeBookIssue",
                        parameters,
                        commandType: CommandType.StoredProcedure,
                        cancellationToken: ct));

                return rows.AsList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error in GetReportDataAsync for Cheque Book Issue Report");
                throw;
            }
        }

    }
}