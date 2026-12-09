using System;
using System.Collections.Generic;

namespace NexgenCosysReport.Models;

public partial class AcoTransaction
{
    public long AcoTransactionId { get; set; }

    public long MemMemberRegistrationId { get; set; }

    public long? MamAccountOpeningId { get; set; }

    public long? LmtLoanIssueId { get; set; }

    public long? AcoMiscellaneousChargesId { get; set; }

    public long? AcoTransactionTypeId { get; set; }

    public long? ShmShareAllotmentId { get; set; }

    public long? HurCollectorId { get; set; }

    public decimal? CashReceived { get; set; }

    public decimal? CashWithdrawl { get; set; }

    public long? MamChequeWithdrawId { get; set; }

    public string? ChequeNo { get; set; }

    public string? ChequeInstitutionName { get; set; }

    public DateTime? ChequeClearanceSendOn { get; set; }

    public string? ChequeClearanceSendOnBs { get; set; }

    public DateTime? ChequeClearanceOn { get; set; }

    public string? ChequeClearanceOnBs { get; set; }

    public decimal? TransactionNumber { get; set; }

    public DateTime? TransactionOn { get; set; }

    public string? TransactionOnBs { get; set; }

    public long? UsmOfficeId { get; set; }

    public bool IsPosted { get; set; }

    public long? AcoVoucherId { get; set; }

    public long? AcoReverseVoucherId { get; set; }

    public string? Description { get; set; }

    public long CreatedBy { get; set; }

    public DateTime CreatedOn { get; set; }

    public long? LastModifiedBy { get; set; }

    public DateTime? LastModifiedOn { get; set; }

    public bool IsEdited { get; set; }

    public bool IsActive { get; set; }

    public bool IsPayable { get; set; }

    public string? DepositOrWithdrawlBy { get; set; }

    public long? AcoLedgerHeadId { get; set; }

    public long? InterestOfMamaccountOpeningId { get; set; }

    public int? SycMemberGroupId { get; set; }

    public long? SycCollectionCenterId { get; set; }

    public long? SycFundPaymentTypeId { get; set; }

    public DateTime? ValueTransactionOn { get; set; }

    public string? ValueTransactionOnBs { get; set; }

    public virtual AcoLedgerHead? AcoLedgerHead { get; set; }

    public virtual AcoMiscellaneousCharge? AcoMiscellaneousCharges { get; set; }

    public virtual AcoTransactionType? AcoTransactionType { get; set; }

    public virtual MamChequeWithdraw? MamChequeWithdraw { get; set; }

    public virtual ShmShareAllotment? ShmShareAllotment { get; set; }

    public virtual SycFundPaymentType? SycFundPaymentType { get; set; }
}
