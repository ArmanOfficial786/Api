namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class SavingTypeWiseIndividualBalanceRequest
    {
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public string? BranchId { get; set; }
        public string BranchName { get; set; } = "All";
        public string? CollectionCenterId { get; set; }
        public string? MemberGroupId { get; set; }
        public string? CollectorId { get; set; }
        public string OrderBy { get; set; } = "SavingType";    // SavingType, Deposit, Withdraw, Balance
        public bool OpeningBalance { get; set; }
        public bool PercentageBalance { get; set; }
        public bool GroupByBranch { get; set; }
        public bool GroupByCollectionCenter { get; set; }
        public bool GroupByMemberGroup { get; set; }
        public bool ViewDetail { get; set; } = true;
        public bool SameCompanyName { get; set; } = true;
        public bool VisualReport { get; set; }
    }

    public class SavingTypeWiseIndividualBalanceRowDto
    {
        public string? SavingType { get; set; }
        public string? BranchName { get; set; }
        public string? CollectionCenterName { get; set; }
        public string? MemberGroupName { get; set; }
        public string? MemberName { get; set; }
        public string? MemberId { get; set; }
        public string? AccountNo { get; set; }
        public decimal Opening { get; set; }
        public decimal Deposit { get; set; }
        public decimal Withdraw { get; set; }
        public decimal Balance { get; set; }
        public decimal Closing { get; set; }

    }

    // Totals are calculated in the view from Rows
    public class SavingTypeWiseIndividualBalanceData
    {
        public List<SavingTypeWiseIndividualBalanceRowDto> Rows { get; set; } = new();
    }

    public class SavingTypeWiseIndividualBalanceReqResponse
    {
    }
}