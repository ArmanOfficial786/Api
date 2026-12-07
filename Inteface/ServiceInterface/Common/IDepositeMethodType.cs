using NexgenCosysReport.Dtos.RequestDtos.Common;

namespace NexgenCosysReport.Inteface.ServiceInterface.Common
{
    public interface IDepositeMethodType
    {
        Task<List<DepositeMethodTypeResponse>> GetAllDepositeMethodType();
    }
}
