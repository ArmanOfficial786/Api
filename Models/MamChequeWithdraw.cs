using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class MamChequeWithdraw
{
    public long MamChequeWithdrawId { get; set; }

    public int MamChequeWithdrawStatusId { get; set; }

    public long MamAccountOpeningId { get; set; }

    public long MamChequeIssueId { get; set; }

    public long UsmOfficeId { get; set; }

    public string ChequeNo { get; set; } = null!;

    public string? Remarks { get; set; }

    public long CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public string? CreatedOnBs { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public string? LastModifiedOnBs { get; set; }

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
