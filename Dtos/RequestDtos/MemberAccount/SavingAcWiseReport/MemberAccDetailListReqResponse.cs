using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class MemberAccountDetailNoRequest : OrderedReportRequest
    {
        public string TillDate { get; set; } = string.Empty;
        public string? BranchIds { get; set; }
        public string BranchName { get; set; } = "All";
        public int MemberType { get; set; } = 0;
        public bool IncludeSaving { get; set; } = true;
        public bool IncludeShare { get; set; } = true;
        public bool IncludeLoan { get; set; } = true;
        public string? SavingTypeId { get; set; }
        public string? ShareTypeId { get; set; }
        public string? LoanTypeId { get; set; }
        public bool SameCompanyName { get; set; } = true;
        public bool VisualReport { get; set; } = false;
    }


    public class MemberAccountDetailNoRowDto
    {
        [SortKey(DashPrefix = true)]
        public string? MemberId { get; set; }
        [SortKey(Name = "MemberName")]
        public string? Name { get; set; }
        public string? Address { get; set; }
        public string? ContactNo { get; set; }
        [SortKey(Desc = true)]
        public decimal Saving { get; set; }
        [SortKey(Desc = true)]
        public decimal Share { get; set; }
        [SortKey(Desc = true)]
        public decimal Loan { get; set; }
    }

    public class MemberAccountDetailNoData
    {
        public List<MemberAccountDetailNoRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
        public decimal TotalSaving { get; set; }
        public decimal TotalShare { get; set; }
        public decimal TotalLoan { get; set; }
    }

    public class MemberAccDetailListReqResponse
    {
    }
}