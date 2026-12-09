using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoLedgerOpeningType
{
    public int AcoLedgerOpeningTypeId { get; set; }

    public string LedgerOpeningType { get; set; } = null!;

    public bool IsActive { get; set; }
}
