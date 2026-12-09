using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class MamChequeIssue
{
    public long MamChequeIssueId { get; set; }

    public long MamAccountOpeningId { get; set; }

    public string ChequeNoFrom { get; set; } = null!;

    public string ChequeNoTo { get; set; } = null!;

    public decimal NoOfSlip { get; set; }

    public long UsmOfficeId { get; set; }

    public DateTime ChequeIssueOn { get; set; }

    public string ChequeIssueOnBs { get; set; } = null!;

    public string? ChequePrintStatus { get; set; }

    public string? Remarks { get; set; }

    /// <summary>
    /// Y = printed, N= not printed
    /// </summary>
    public long CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public string? CreatedOnBs { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public string? LastModifiedOnBs { get; set; }

    public bool IsActive { get; set; }
}
