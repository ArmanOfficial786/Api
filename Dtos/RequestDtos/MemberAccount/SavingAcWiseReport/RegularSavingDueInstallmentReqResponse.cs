namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class RegularSavingDueInstallmentRequest
    {
        public string TillDate { get; set; } = string.Empty;
        public string BranchSelected { get; set; } = string.Empty;
        public string? BranchName { get; set; }
        public long DepositTypeId { get; set; } = -1;
        public int DepositMethodTypeId { get; set; } = -1;
        public string? InstallmentAmount { get; set; }
        public long CollectorId { get; set; } = -1;
        public string OrderBy { get; set; } = "-1";
        public bool IncludeInterest { get; set; } = true;
        public bool VisualReport { get; set; } = false;
    }

    public class RegularSavingDueInstallmentResponse
    {
        public string? MemberId { get; set; }
        public string? MemberName { get; set; }
        public string? AccountNo { get; set; }
        public string? InstallmentType { get; set; }
        public int InstallmentCount { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
