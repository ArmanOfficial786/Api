using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;

namespace NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport
{
    public interface IRegularSavingDueInstallment
    {
        Task<List<RegularSavingDueInstallmentResponse>> GetRegularSavingDueInstallmentAsync(
         RegularSavingDueInstallmentRequest request);
    }
}
