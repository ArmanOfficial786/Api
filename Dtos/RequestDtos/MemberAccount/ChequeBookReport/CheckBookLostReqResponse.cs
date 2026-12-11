using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.ChequeBookReport
{
    public class ChequeBookLostRequestDto : OrderedReportRequest
    {
        public string? MemberId { get; set; } = "-1";
        public string? MemberName { get; set; }
        public string FromDateBs { get; set; } = string.Empty;
        public string ToDateBs { get; set; } = string.Empty;
        public string BranchIds { get; set; } = "-1";
        public string BranchName { get; set; } = "All Branches";
        public string ReportView { get; set; } = "Date";
        public bool VisualReport { get; set; }
    }

    public class ChequeBookLostRowDto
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
        public string? ChequeIssueOnBs { get; set; }

        [SortKey(Name = "ChequeIssueDate")]
        public string? ChequeIssueDateBs => ChequeIssueOnBs;
        public string? ChequeLostDate { get; set; }

        [SortKey(Name = "LostDate")]
        public string? LostDateBs => ChequeLostDate;
        public string? UserName { get; set; }
        [SortKey]
        public string? Operator => UserName;
    }
}