using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class ShmShareAllotment
{
    public long ShmShareAllotmentId { get; set; }

    public long MemMemberRegistrationId { get; set; }

    public long UsmOfficeId { get; set; }

    public int ShmShareTypeId { get; set; }

    public long? ParentId { get; set; }

    public decimal ShareNo { get; set; }

    public decimal? ShareNoFrom { get; set; }

    public decimal? ShareNoTo { get; set; }

    public DateTime SharePurchaseOn { get; set; }

    public string SharePurchaseOnBs { get; set; } = null!;

    public DateTime ShareHoldingPeriodFromOn { get; set; }

    public string ShareHoldingPeriodFromOnBs { get; set; } = null!;

    public decimal? ShareFaceValue { get; set; }

    public decimal? SharePremium { get; set; }

    public decimal? SharePurchaseAmount { get; set; }

    public DateTime? ShareReturnedOn { get; set; }

    public string? ShareReturnedOnBs { get; set; }

    public DateTime? ShareTransferredOn { get; set; }

    public string? ShareTransferredOnBs { get; set; }

    public string? Remarks { get; set; }

    public long CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public string? CreatedOnBs { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public string? LastModifiedOnBs { get; set; }

    public bool IsTransferred { get; set; }

    public bool IsActive { get; set; }

    public bool IsReturned { get; set; }

    public bool IsBonusShare { get; set; }

    public long? PreviousMemberId { get; set; }

    public decimal? CertificateNo { get; set; }

    public bool? IsVerified { get; set; }

    public long? VerfiedBy { get; set; }

    public DateTime? VerfiedOn { get; set; }

    public decimal? TobeReturnedShare { get; set; }

    public long? MemberIdToBeTransfer { get; set; }

    public bool IsRequestTransfer { get; set; }

    public bool IsRequestReturn { get; set; }

    public bool IsDelete { get; set; }

    public virtual ICollection<AcoTransaction> AcoTransactions { get; set; } = new List<AcoTransaction>();
}
