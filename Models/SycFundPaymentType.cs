using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class SycFundPaymentType
{
    public long SycFundPaymentTypeId { get; set; }

    public string TypeName { get; set; } = null!;

    public long CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
