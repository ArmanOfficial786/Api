//// Dtos/RequestDtos/AccountOperation/DepositWithdrawMaxAmountRangeRequest.cs
//using NexgenCosysReport.Utils.Report;

//namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
//{
//    public class DepositWithdrawMaxAmountRangeRequest : OrderedReportRequest
//    {
//        public string? FromDate { get; set; }    // Nepali "yyyy/MM/dd"
//        public string? ToDate { get; set; }     // Nepali "yyyy/MM/dd"
//        public string BranchIds { get; set; } = "-1";          // comma-separated office ids
//        public string BranchName { get; set; } = "All";
//        public int TransactionType { get; set; } = 1;          // 1=Deposit, 2=Withdraw, 3=Both
//        public decimal Amount { get; set; } = 1000000;
//        public bool SameCompanyName { get; set; } = true;
//        public bool VisualReport { get; set; } = false;
//    }
//    public class DepositWithdrawMaxAmountRowDto
//    {
//        [SortKey(DashPrefix = true)]
//        public string? MemberId { get; set; }
//        [SortKey(Name = "MemberName")]
//        public string? MemberName { get; set; }
//        [SortKey(Name = "Account", DashPrefix = true)]
//        public string? AccountNo { get; set; }
//        [SortKey(Name = "Date")]
//        public string? TransactionDateBs { get; set; }
//        public DateTime? TransactionDate { get; set; }
//        [SortKey(Name = "Deposit", Desc = true)]
//        public decimal DepositAmount { get; set; }
//        [SortKey(Name = "Withdraw", Desc = true)]
//        public decimal WithdrawAmount { get; set; }
//        public string? Particulars { get; set; }
//    }

//    public class DepositWithdrawMaxAmountData
//    {
//        public List<DepositWithdrawMaxAmountRowDto> Rows { get; set; } = new();
//        public int TotalRecords { get; set; }
//        public decimal TotalDeposit { get; set; }
//        public decimal TotalWithdraw { get; set; }
//    }
//}





// Dtos/RequestDtos/MemberAccount/SavingAcWiseReport/DepositWithdrawMaxAmountRangeRequest.cs
using NexgenCosysReport.Utils.Report;
using System.ComponentModel.DataAnnotations;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class DepositWithdrawMaxAmountRangeRequest : OrderedReportRequest
    {
        public string? FromDate { get; set; }    // Nepali "yyyy/MM/dd"
        public string? ToDate { get; set; }      // Nepali "yyyy/MM/dd"
        public string BranchIds { get; set; } = "-1";          // comma-separated office ids ("-1" = All is ignored)
        public string BranchName { get; set; } = "All";

        [Range(1, 3)]
        public int TransactionType { get; set; } = 1;          // 1=Deposit, 2=Withdraw, 3=Both

        public decimal Amount { get; set; } = 100000;          // webform default: 1,00,000.00
        public bool SameCompanyName { get; set; } = true;
        public bool VisualReport { get; set; } = false;
    }

    public class DepositWithdrawMaxAmountRowDto
    {
        [SortKey(DashPrefix = true)]
        public string? MemberId { get; set; }

        [SortKey(Name = "MemberName")]
        public string? MemberName { get; set; }

        [SortKey(Name = "Account")]                // webform: order by AccountNo (plain text)
        public string? AccountNo { get; set; }

        [SortKey(Name = "Date")]
        public string? TransactionDateBs { get; set; }

        public DateTime? TransactionDate { get; set; }

        [SortKey(Name = "Deposit", Desc = true)]
        public decimal DepositAmount { get; set; }

        [SortKey(Name = "Withdraw", Desc = true)]
        public decimal WithdrawAmount { get; set; }

        public string? Particulars { get; set; }
    }

    public class DepositWithdrawMaxAmountData
    {
        public List<DepositWithdrawMaxAmountRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
        public decimal TotalDeposit { get; set; }
        public decimal TotalWithdraw { get; set; }
    }
}