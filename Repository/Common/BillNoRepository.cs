using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NexgenCosysReport.DbContext;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using System.Data;
using System.Globalization;

namespace NexgenCosysReport.Repository.Common
{
    /// <summary>Webform: CMemberAccountManagementReports.GetBillNoDetails, called with its default arguments.</summary>
    public class BillNoRepository : IBillNo
    {
        // ── default arguments of GetBillNoDetails(usmOfficeIds, usmUserId, fromdate, todate) ──
        private const string DefaultOfficeIds = "-1";   // "-1" = all offices
        private const long DefaultUserId = -1;          // "-1" = all users
        private const string? DefaultFromDate = null;   // null = no date filter (English yyyyMMdd if you set one)
        private const string? DefaultToDate = null;

        private const string CacheKey = "billno:default";
        private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(60);

        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<BillNoRepository> _logger;

        public BillNoRepository(AppDbContext context, IMemoryCache cache, ILogger<BillNoRepository> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        public async Task<List<BillNoOptionResponse>> GetBillNoListAsync(CancellationToken ct = default)
        {
            // the SP runs once, then the list is reused for 60 seconds
            return await _cache.GetOrCreateAsync(CacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheTime;
                return LoadAsync(ct);
            }) ?? new List<BillNoOptionResponse>();
        }

        // same text the webform builds
        private static string BuildFilter()
        {
            var filter = string.Empty;

            if (DefaultOfficeIds != "-1")
                filter = " and T.UsmOfficeId in (" + DefaultOfficeIds + ")";

            if (DefaultUserId != -1)
                filter += " and T.CreatedBy = " + DefaultUserId;

            if (DefaultFromDate != null && DefaultToDate != null)
                filter += " and T.TransactionOn >= '" + DefaultFromDate + "' and T.TransactionOn <= '" + DefaultToDate + "' ";

            return filter;
        }

        private async Task<List<BillNoOptionResponse>> LoadAsync(CancellationToken ct)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var filter = BuildFilter();

            await using var connection = new SqlConnection(_context.Database.GetConnectionString());
            var raw = await connection.QueryAsync(new CommandDefinition(
                "sp_5_43_GetBillNo",
                new { SqlFilterExp = filter },
                commandType: CommandType.StoredProcedure,
                commandTimeout: 120,
                cancellationToken: ct));

            var result = new List<BillNoOptionResponse>();
            string? billKey = null, idKey = null;

            foreach (var r in raw)
            {
                var row = (IDictionary<string, object>)r;

                if (billKey == null)   // resolve the column names once, from the first row
                {
                    var keys = row.Keys.ToList();
                    string? Pick(params string[] names) =>
                        names.Select(n => keys.FirstOrDefault(k => k.Equals(n, StringComparison.OrdinalIgnoreCase)))
                             .FirstOrDefault(k => k != null);

                    billKey = Pick("BillNo", "TransactionNumber", "BillNumber") ?? keys[0];
                    idKey = Pick("Id", "BillNoId", "AcoTransactionId", "TransactionId") ?? billKey;
                }

                var bill = row[billKey] is DBNull ? "" : Convert.ToString(row[billKey], CultureInfo.InvariantCulture) ?? "";
                var id = long.TryParse(Convert.ToString(row[idKey!], CultureInfo.InvariantCulture), out var parsed) ? parsed : 0;

                result.Add(new BillNoOptionResponse { Id = id, BillNo = bill });
            }

            _logger.LogInformation("sp_5_43_GetBillNo [{Filter}] -> {Rows} rows in {Ms} ms",
                filter, result.Count, sw.ElapsedMilliseconds);

            return result;
        }
    }
}