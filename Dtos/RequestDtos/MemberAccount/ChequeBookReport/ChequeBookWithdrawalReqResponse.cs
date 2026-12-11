using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport
{
    public class ChequeBookWithdrawalRequestDto : OrderedReportRequest
    {
        public string AccountId { get; set; } = "-1";
        public string AccountNo { get; set; } = string.Empty;
        public string MemberId { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public bool VisualReport { get; set; } = false;
    }

    public class ChequeBookWithdrawalRowDto
    {
        [SortKey]
        public string? MemberId { get; set; }
        public string? Name { get; set; }
        [SortKey]
        public string? MemberName => Name;
        [SortKey(DashPrefix = true)]
        public string? AccountNo { get; set; }
        [SortKey]
        public long? ChequeNo { get; set; }
        public string? ChequeDate { get; set; }
        public string? ChequeDateBs { get; set; }
        [SortKey]
        public DateTime? Date { get; set; }
        public string? WithdrawalDate => Date?.ToString("yyyy-MM-dd");
        public string? WithdrawalDateBs => Date?.ToString("MM/dd/yyyy");
        public string? Status { get; set; }
        //public string? Remarks { get; set; }
        //public string? BranchName { get; set; }
        //public string? Operator { get; set; }
        //public string? LastModifiedOn { get; set; }
        //public string? LastModifiedBy { get; set; }
        //public decimal? WithdrawalAmount { get; set; }
        //public string? ChequeWithdrawStatus { get; set; }
    }

    //public class ChequeBookWithdrawalData
    //{
    //    public List<ChequeBookWithdrawalRowDto> Rows { get; set; } = new();
    //    public int TotalRecords { get; set; }
    //    public int TotalWithdrawals { get; set; }
    //    public string? AccountNo { get; set; }
    //    public string? MemberId { get; set; }
    //    public string? MemberName { get; set; }
    //    public string? OrderBy { get; set; }
    //}
    //public class ChequeBookWithdrawalReqResponse
    //{
    //}
}
