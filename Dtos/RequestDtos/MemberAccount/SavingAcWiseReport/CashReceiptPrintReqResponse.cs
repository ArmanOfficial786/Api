namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class CashReceiptPrintRequest
    {
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public long BillId { get; set; } = -1;                   // value of the Bill No dropdown (transaction id)
        public string? BillNo { get; set; }                      // text of the dropdown, display only
        public string ViewType { get; set; } = "Bill";           // Bill | Detail
        public string Language { get; set; } = "English";        // English | Nepali
        public string PrintType { get; set; } = "Double";        // Single | Double
        public bool PrintOnPos { get; set; }
        public bool ShowBalance { get; set; }
        public bool DetailNarration { get; set; } = true;
    }

    public class CashReceiptPrintData
    {
        public string? MemberId { get; set; }
        public string? MemberName { get; set; }
        public string? BillNo { get; set; }
        public string? PaymentDate { get; set; }
        public string? ReceivedBy { get; set; }
        public decimal Balance { get; set; }                     // bill amount (WebForms uses it for the words)
        public string AmountInWords { get; set; } = string.Empty;

        // Result set of the SP, in the SP's column order
        public List<string> Columns { get; set; } = new();
        public List<Dictionary<string, string>> Rows { get; set; } = new();
    }

}
