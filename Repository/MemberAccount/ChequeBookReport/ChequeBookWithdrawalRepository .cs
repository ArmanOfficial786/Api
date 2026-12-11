// Repositories/MemberAccount/ChequeBookReport/ChequeBookWithdrawalRepository.cs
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
    public class ChequeBookWithdrawalRepository : IChequeBookWithdrawal
    {
        private readonly AppDbContext _context;
        private readonly IDateConverterService _dateConverter;
        private readonly ILogger<ChequeBookWithdrawalRepository> _logger;

        public ChequeBookWithdrawalRepository(
            AppDbContext context,
            IDateConverterService dateConverter,
            ILogger<ChequeBookWithdrawalRepository> logger)
        {
            _context = context;
            _dateConverter = dateConverter;
            _logger = logger;
        }

        public async Task<List<ChequeBookWithdrawalRowDto>> GetReportDataAsync(ChequeBookWithdrawalRequestDto request, CancellationToken ct = default)
        {
            try
            {
                using var connection = new SqlConnection(_context.Database.GetConnectionString());
                await connection.OpenAsync(ct);

                var sqlFilterExp = new StringBuilder();

                if (request.AccountId != "-1")
                {
                    sqlFilterExp.Append($" AND c.MamAccountOpeningId = {request.AccountId}");
                }

                sqlFilterExp.Append(string.Empty);

                var parameters = new DynamicParameters();
                parameters.Add("@SqlFilterExp", sqlFilterExp.ToString(), DbType.String, size: -1);


                var rows = await connection.QueryAsync<ChequeBookWithdrawalRowDto>(
                   new CommandDefinition(
                       "sp_5_43_GetChequeWithdrawl",
                       parameters,
                       commandType: CommandType.StoredProcedure,
                       cancellationToken: ct));

                return rows.AsList();


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetReportDataAsync for Cheque Book Withdrawal Report");
                throw;
            }
        }


    }
}