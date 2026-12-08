using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class MemberPenaltyDepositWithdrawRequest : OrderedReportRequest
    {
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public string BranchIds { get; set; } = "-1";
        public string BranchName { get; set; } = "All";
        public int TransactionType { get; set; } = 1;
        public decimal Amount { get; set; }
        public bool SameCompanyName { get; set; } = true;
        public bool VisualReport { get; set; }
    }

    public class MemberPenaltyDepositWithdrawRowDto
    {
        [SortKey]
        public string? MemberId { get; set; }
        [SortKey]
        public string? MemberName { get; set; }
        public string? Address { get; set; }
        public string? Contact { get; set; }
        [SortKey(Name = "Penalty", Desc = true)]
        public decimal PenaltyAmount { get; set; }
        [SortKey(Name = "Deposit", Desc = true)]
        public decimal DepositAmount { get; set; }
        [SortKey(Name = "Withdraw", Desc = true)]
        public decimal WithdrawAmount { get; set; }
        [SortKey(Name = "Balance", Desc = true)]
        public decimal BalanceAmount { get; set; }
    }

    public class MemberPenaltyDepositWithdrawData
    {
        public List<MemberPenaltyDepositWithdrawRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
        public decimal TotalPenalty { get; set; }
        public decimal TotalDeposit { get; set; }
        public decimal TotalWithdraw { get; set; }
        public decimal TotalBalance { get; set; }
    }

    public class MemberPenaltyDepositeWithdrawReqRespone
    {
    }
}