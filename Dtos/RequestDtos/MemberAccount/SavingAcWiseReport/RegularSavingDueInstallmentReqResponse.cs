namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    using NexgenCosysReport.Utils.Report;

    public class RegularSavingDueInstallmentRequest : OrderedReportRequest
    {
        public string TillDate { get; set; } = string.Empty;
        public string BranchSelected { get; set; } = string.Empty;
        public string? BranchName { get; set; }
        public long DepositTypeId { get; set; } = -1;
        public int DepositMethodTypeId { get; set; } = -1;
        public string? InstallmentAmount { get; set; }
        public long CollectorId { get; set; } = -1;
        public bool IncludeInterest { get; set; } = true;
        public bool VisualReport { get; set; } = false;
    }

    public class RegularSavingDueInstallmentResponse
    {
        [SortKey(DashPrefix = true)]
        public string? MemberId { get; set; }

        [SortKey]
        public string? MemberName { get; set; }

        [SortKey(DashPrefix = true)]
        public string? AccountNo { get; set; }

        [SortKey]
        public string? InstallmentType { get; set; }

        [SortKey(Name = "Count", Desc = true)]
        public int InstallmentCount { get; set; }

        [SortKey(Desc = true)]
        public decimal InstallmentAmount { get; set; }

        [SortKey(Name = "TotalDueAmount", Desc = true)]
        public decimal TotalAmount { get; set; }
    }
}
