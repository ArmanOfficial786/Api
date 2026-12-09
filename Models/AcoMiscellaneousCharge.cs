using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoMiscellaneousCharge
{
    public long AcoMiscellaneousChargesId { get; set; }

    public string MiscellaneousCharges { get; set; } = null!;

    public decimal? Commission { get; set; }

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedOn { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public bool IsActive { get; set; }

    public string? MiscellaneousChargesInNepali { get; set; }

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
