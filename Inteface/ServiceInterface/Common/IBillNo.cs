using NexgenCosysReport.Dtos.RequestDtos.Common;

namespace NexgenCosysReport.Inteface.ServiceInterface.Common
{
    public interface IBillNo
    {
        Task<List<BillNoOptionResponse>> GetBillNoListAsync(CancellationToken ct = default);
    }
}