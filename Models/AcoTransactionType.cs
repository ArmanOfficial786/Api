using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoTransactionType
{
    public long AcoTransactionTypeId { get; set; }

    public string TransactionType { get; set; } = null!;

    public string? Description { get; set; }

    public string Descr { get; set; } = null!;

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
