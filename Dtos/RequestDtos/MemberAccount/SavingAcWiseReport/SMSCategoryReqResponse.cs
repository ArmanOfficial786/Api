using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class SMSCategoryRequest : OrderedReportRequest
    {
        public string? BranchId { get; set; }
        public string BranchName { get; set; } = "All";
        public string? SmsCategoryId { get; set; }

        public bool VisualReport { get; set; } = false;
    }


    public class SMSCategoryRowDto
    {
        [SortKey(DashPrefix = true)]
        public string? MemberId { get; set; }
        [SortKey]
        public string? MemberName { get; set; }
        [SortKey(DashPrefix = true)]
        public string? AccountNo { get; set; }
        public string? DepositTypeName { get; set; }
        [SortKey(Name = "AccountOpenDate")]
        public string? DateOfAccountOpen { get; set; }
        [SortKey(Name = "SmsCriteria")]
        public string? SMSCriteria { get; set; }
        public string? SMSMessage { get; set; }
        public decimal Balance { get; set; }
    }

    public class SMSCategoryData
    {
        public List<SMSCategoryRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
    }

    public class SMSCategoryReqResponse
    {
    }
}
