using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;

namespace NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport
{
    public interface IDepositeStatement
    {
        Task<DepositStatementData> GetDepositStatement(DepositStatementRequestDto request);
    }
}