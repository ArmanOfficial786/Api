//using NexgenCosysReport.Utils.Report;

//namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
//{
//    public class DepositUnverifiedRequest : OrderedReportRequest
//    {
//        public string? FromDate { get; set; }
//        public string? ToDate { get; set; }
//        public string? MemberId { get; set; }
//        public string? MemberName { get; set; }
//        public string? BranchIds { get; set; }
//        public string BranchName { get; set; } = "All";
//        public string? DepositTypeId { get; set; }
//        public string? CollectorId { get; set; }
//        public string ReportType { get; set; } = "A";
//        public bool VisualReport { get; set; } = false;
//    }


//    public class DepositUnverifiedRowDto
//    {
//        [SortKey(DashPrefix = true)]
//        public string? MemberId { get; set; }
//        [SortKey]
//        public string? MemberName { get; set; }
//        [SortKey(DashPrefix = true)]
//        public string? AccountNo { get; set; }
//        public string? DepositTypeName { get; set; }
//        [SortKey(Name = "AccountOpenDate")]
//        public string? AccountOpenDate { get; set; }   // bound from SP's "AccountOpenOnBs"
//        [SortKey(Name = "Collector")]
//        public string? CollectorName { get; set; }     // bound from SP's "Collector"
//        [SortKey]
//        public string? VerifiedTill { get; set; }
//        [SortKey]
//        public string? VerifiedDate { get; set; }
//        [SortKey]
//        public string? VerifiedBy { get; set; }
//        public bool IsVerified { get; set; }            // set in code, not bound from SQL
//        public decimal Balance { get; set; }
//        public string? Status { get; set; }
//    }

//    public class DepositUnverifiedData
//    {
//        public List<DepositUnverifiedRowDto> Rows { get; set; } = new();
//        public int TotalRecords { get; set; }
//        public int VerifiedCount { get; set; }
//        public int UnverifiedCount { get; set; }
//    }

//    public class DepositUnverifiedReqResponse
//    {
//    }
//}





using NexgenCosysReport.Utils.Report;

namespace NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport
{
    public class DepositUnverifiedRequest : OrderedReportRequest
    {
        public string? FromDate { get; set; }
        public string? ToDate { get; set; }
        public string? MemberId { get; set; }
        public string? MemberName { get; set; }
        public string? BranchIds { get; set; }
        public string BranchName { get; set; } = "All";
        public string? DepositTypeId { get; set; }
        public string? CollectorId { get; set; }
        public string ReportType { get; set; } = "A";
        public bool VisualReport { get; set; }
    }

    public class DepositUnverifiedRowDto
    {
        [SortKey(DashPrefix = true)]
        public string? MemberId { get; set; }
        [SortKey]
        public string? MemberName { get; set; }
        [SortKey(DashPrefix = true)]
        public string? AccountNo { get; set; }
        public string? DepositTypeName { get; set; }
        [SortKey(Name = "AccountOpenDate")]
        public string? AccountOpenDate { get; set; }   // bound from SP's "AccountOpenOnBs"
        [SortKey(Name = "Collector")]
        public string? CollectorName { get; set; }     // bound from SP's "Collector"
        [SortKey]
        public string? VerifiedTill { get; set; }
        [SortKey]
        public string? VerifiedDate { get; set; }
        public string? VerifiedTime { get; set; }      // Verified report only
        [SortKey]
        public string? VerifiedBy { get; set; }
        public string? Address { get; set; }           // Unverified report only
        public string? Contact { get; set; }           // Unverified report only
        public bool IsVerified { get; set; }           // set in code, not bound from SQL
        public decimal Balance { get; set; }
        public string? Status { get; set; }
    }

    public class DepositUnverifiedData
    {
        public List<DepositUnverifiedRowDto> Rows { get; set; } = new();
        public int TotalRecords { get; set; }
        public int VerifiedCount { get; set; }
        public int UnverifiedCount { get; set; }
    }

    public class DepositUnverifiedReqResponse
    {
    }
}