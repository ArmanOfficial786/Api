using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport
{

    public class ChequeBookIssueRequestDto : OrderedReportRequest
    {

        public string? MemberId { get; set; } = "-1";
        public string MemberName { get; set; } = string.Empty;
        public string FromDateBs { get; set; } = string.Empty;
        public string ToDateBs { get; set; } = string.Empty;
        public string BranchIds { get; set; } = "-1";
        public string BranchName { get; set; } = "All Branches";
        // public string OrderBy { get; set; } = "Member Id";
        public string ReportView { get; set; } = "Date";
        public bool VisualReport { get; set; } = false;
    }
    /// <summary>row of the Cheque Book Issue report  consumed by the view.</summary>
    public class ChequeBookIssueRowDto
    {
        [SortKey]
        public string? MemberId { get; set; }
        //[Column("Name")] Dapper don't allow for column atrribute, so we can use the property name as "Name" and create a new property "MemberName" that returns the value of "Name".
        //public string? MemberName { get; set; }
        public string? Name { get; set; }
        [SortKey]
        public string? MemberName => Name;
        [SortKey(DashPrefix = true)]
        public string? AccountNo { get; set; }
        [SortKey]
        public string? ChequeIssueDate { get; set; }
        public string? IssueDate { get; set; }
        public string? ChequeIssueDateBs => IssueDate; // bound from SP's "IssueDate"
        [SortKey]
        public long? ChequeNoFrom { get; set; }
        public long? ChequeNoTo { get; set; }
        public int? TotalCheques { get; set; }
        public string? Status { get; set; }
        public string? Remarks { get; set; }
        public string? BranchName { get; set; }
    }
}
