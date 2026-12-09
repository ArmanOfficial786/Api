using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoAccountType
{
    public int AcoAccountTypeId { get; set; }

    public string AccountType { get; set; } = null!;

    public string? AccountTypeInNepali { get; set; }
}
