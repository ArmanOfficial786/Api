using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport;

namespace NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.ChequeBookReport
{
    public interface IChequeBookLost
    {
        Task<List<ChequeBookLostRowDto>> GetReportDataAsync(ChequeBookLostRequestDto request, CancellationToken ct = default);
    }
}
