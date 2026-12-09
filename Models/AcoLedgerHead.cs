using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoLedgerHead
{
    public long AcoLedgerHeadId { get; set; }

    public long ParentId { get; set; }

    public long NodeLevel { get; set; }

    public string? LedgerNo { get; set; }

    public string LedgerHead { get; set; } = null!;

    public int? AcoAccountTypeId { get; set; }

    public decimal? OpeningBalance { get; set; }

    public int AcoLedgerOpeningTypeId { get; set; }

    public string? Description { get; set; }

    public bool? IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public bool IsEditable { get; set; }

    /// <summary>
    /// 1=Never go to minus, 0=no checking
    /// </summary>
    public bool IsNaturalValue { get; set; }

    public string? LedgerHeadInNepali { get; set; }

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
