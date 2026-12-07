using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;

namespace NexgenCosysReport.Repository.Common
{
    public class DepositeMethodTypeRepository : IDepositeMethodType
    {
        private readonly AppDbContext _context;

        public DepositeMethodTypeRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<DepositeMethodTypeResponse>> GetAllDepositeMethodType()
        {
            const string sql = @"
                SELECT SycDepositMethodTypeId AS DepositeMethodTypeId,
                       DepositMethodType      AS DepositeMethodTypeName
                FROM SycDepositMethodType
                ORDER BY SycDepositMethodTypeId";

            await using var connection = new SqlConnection(_context.Database.GetConnectionString());
            var depositeMethodTypes = await connection.QueryAsync<DepositeMethodTypeResponse>(sql);
            return depositeMethodTypes.AsList();
        }
    }
}