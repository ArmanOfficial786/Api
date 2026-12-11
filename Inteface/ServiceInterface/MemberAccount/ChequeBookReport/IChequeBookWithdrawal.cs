using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport;

namespace NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.ChequeBookReport
{
    public interface IChequeBookWithdrawal
    {
        Task<List<ChequeBookWithdrawalRowDto>> GetReportDataAsync(ChequeBookWithdrawalRequestDto request, CancellationToken ct = default);
    }
}
