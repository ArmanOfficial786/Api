using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class MemberAccountDetailRequest : OrderedReportRequest
    {
        public string TillDate { get; set; } = string.Empty;           // Nepali "yyyy/MM/dd"
        public string BranchIds { get; set; } = "-1";                  // comma-separated office ids ("-1" = All is ignored)
        public string BranchName { get; set; } = "All";                // the selected branch names, printed in the title block
        public string DepositTypeId { get; set; } = "-1";              // SycDepositTypeId
        public string MemberId { get; set; } = string.Empty;           // Member ID (string) -> resolved to registration id
        public string MemberName { get; set; } = string.Empty;
        public long? MemberRegistrationId { get; set; }
        public int Status { get; set; }                                // 1=Opened, 2=Closed, 3=With Balance; anything else = All (webform)
        public string CollectorId { get; set; } = "-1";
        public string CollectionCenterId { get; set; } = "-1";
        public string MemberGroupId { get; set; } = "-1";
        public bool EnableCollectionCenterGroup { get; set; }
        public bool EnableMemberGroupGroup { get; set; }
        public bool SameCompanyName { get; set; } = true;              // header only: default company header instead of the branch's
        public List<string> SelectedColumns { get; set; } = new List<string>();   // webform field values or the API keys
        public bool VisualReport { get; set; }
    }

    public class MemberAccountDetailRowDto
    {
        // the sort names are the webform's Order By values
        // Member Id / Account No: order by substring(x,1,len-charindex('-')), x  -> DashPrefix
        [SortKey(Name = "Member Id", DashPrefix = true)]
        public string? MemberId { get; set; }

        [SortKey(Name = "Member Name")]
        public string? MemberName { get; set; }

        public string? PermanentAddress { get; set; }
        public string? TemporaryAddress { get; set; }
        public string? ContactNo { get; set; }
        public string? BirthOnBS { get; set; }
        public string? CitizenshipNo { get; set; }
        public string? FatherName { get; set; }
        public string? MotherName { get; set; }
        public string? SpouseName { get; set; }
        public string? RegisteredOn { get; set; }
        public string? SavingAccountType { get; set; }

        [SortKey(Name = "Account No", DashPrefix = true)]
        public string? AccountNo { get; set; }

        public string? AccountOpenOn { get; set; }
        public string? MatureDate { get; set; }
        public string? InterestTransferType { get; set; }

        [SortKey(Name = "Interest Rate", Desc = true)]
        public decimal? InterestRate { get; set; }

        public decimal? TaxRate { get; set; }
        public string? InterestTransferAccount { get; set; }
        public decimal? FreezeAmount { get; set; }
        public decimal? GuaranteeAmount { get; set; }
        public decimal? InstallmentAmount { get; set; }
        public string? InstallmentType { get; set; }
        public int? DueCount { get; set; }

        [SortKey(Name = "Deposit", Desc = true)]
        public decimal? Deposit { get; set; }

        // "Withdrawl" is the webform's spelling
        [SortKey(Name = "Withdrawl", Desc = true)]
        public decimal? Withdraw { get; set; }

        [SortKey(Name = "Balance", Desc = true)]
        public decimal? Balance { get; set; }

        public string? CollectionCenter { get; set; }
        public string? MemberGroup { get; set; }
        public string? CollectorName { get; set; }
        public int? StatusId { get; set; }
        public string? StatusName { get; set; }
    }

    public class MemberAccountDetailData
    {
        public List<MemberAccountDetailRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
        public decimal TotalDeposit { get; set; }
        public decimal TotalWithdraw { get; set; }
        public decimal TotalBalance { get; set; }
    }

    public class MemberAccountDetailReqResponse
    {
    }
}