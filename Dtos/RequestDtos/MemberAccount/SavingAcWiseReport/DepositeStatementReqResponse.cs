namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class DepositStatementRequestDto
    {
        public string AccountNo { get; set; } = string.Empty;
        public string FromDateBs { get; set; } = string.Empty;
        public string ToDateBs { get; set; } = string.Empty;
        public bool EnableInterest { get; set; } = false;      // "Generate Interest" -> SP @SqlInterest
        public bool EnableBillNumber { get; set; } = false;
        public bool EntryBy { get; set; } = false;
        public bool ValueDate { get; set; } = true;
        public bool SameCompanyName { get; set; } = true;
        public string Language { get; set; } = "English";
        public bool CustomNarration { get; set; } = false;
        public bool VisualReport { get; set; } = false;
        public bool ViewInterest { get; set; } = false;
        public bool NepaliDate { get; set; } = true;
        public bool EnglishDate { get; set; } = false;
    }

    public class DepositStatementData
    {
        public List<DepositStatementRowDto> Rows { get; set; } = new();
        public DepositStatementMemberDetailDto? MemberDetail { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public string? AccountNo { get; set; }
        public string? FromDateBs { get; set; }
        public string? ToDateBs { get; set; }
        public bool HasVerification { get; set; }
        public string? VerifiedTillBs { get; set; }
        public long? OfficeId { get; set; }
        public string? OfficeName { get; set; }
        public int TotalRecords { get; set; }
        public long? MamAccountOpeningId { get; set; }
    }

    /// <summary>One statement line. S.No is generated in the view.</summary>
    public class DepositStatementRowDto
    {
        public string? Date { get; set; }          // SP: TransactionOn   (English, MM/dd/yyyy)
        public string? DateBs { get; set; }        // SP: TransactionOnBs (Nepali)
        public string? ValueDate { get; set; }     // SP: ValueDateOn     (English, MM/dd/yyyy)
        public string? ValueDateBs { get; set; }   // SP: ValueDateOnBs   (Nepali)
        public string? Particulars { get; set; }   // SP: Description (without the " EntryBy: ..." tail)
        public string? BillNo { get; set; }        // SP: TN
        public decimal? Deposit { get; set; }      // SP: DepositAmount
        public decimal? Withdraw { get; set; }     // SP: WithdrawlAmount
        public decimal Balance { get; set; }       // SP: Balance
        public string? EntryBy { get; set; }       // tail of the SP's Description

        // Only filled when "Generate Interest" is ticked (@SqlInterest = 1)
        public decimal? Interest { get; set; }       // SP: Interest     (daily and monthly types)
        public decimal? InterestRate { get; set; }   // SP: InterestRate (daily-minimum type only)
    }

    /// <summary>
    /// Bound by Dapper straight from sp_5_43_GetDepositStatementMemberDetails[Nepali],
    /// so the settable properties carry the SP's column names. The older names below are
    /// read-only aliases, so the views keep working unchanged.
    /// </summary>
    public class DepositStatementMemberDetailDto
    {
        public string? MemberId { get; set; }
        public string? MemberName { get; set; }
        public string? AccountNo { get; set; }
        public string? Address { get; set; }
        public decimal? InterestRate { get; set; }
        public string? OfficeName { get; set; }

        public string? AccountType { get; set; }          // SP: AccountType
        public string? PhoneNo { get; set; }              // SP: PhoneNo
        public string? AccountOpenedDate { get; set; }    // SP: AccountOpenedDate

        public string? DepositTypeName => AccountType;
        public string? MobileNo => PhoneNo;
        public string? AccountOpenDate => AccountOpenedDate;
    }

    public class DepositeStatementReqResponse
    {
    }
}