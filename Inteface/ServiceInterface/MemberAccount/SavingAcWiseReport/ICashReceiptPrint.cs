using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;

namespace NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport
{
    public interface ICashReceiptPrint
    {
        /// <summary>"View Bill": one receipt.</summary>
        Task<CashReceiptPrintData> GetBillAsync(CashReceiptPrintRequest request);

        /// <summary>"View Detail": the transactions of one bill.</summary>
        Task<CashReceiptPrintData> GetDetailAsync(CashReceiptPrintRequest request);
    }
}



