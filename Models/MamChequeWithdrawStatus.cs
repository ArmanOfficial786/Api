using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class MamChequeWithdrawStatus
{
    public int MamChequeWithdrawStatusId { get; set; }

    public string ChequeWithdrawStatus { get; set; } = null!;

    public string? Description { get; set; }
}
