using NexgenCosysReport.Dtos.RequestDtos.Common;

namespace NexgenCosysReport.Inteface.ServiceInterface.Common
{
    public interface IDepositStatementVerification
    {
        /// <summary>Account number of an account opening; null when it does not exist.</summary>
        Task<string?> GetAccountNo(long mamAccountOpeningId);

        /// <summary>"Passbook Verified Till" line; null when the account does not exist.</summary>
        Task<VerificationStatusDto?> GetVerificationStatus(long mamAccountOpeningId);

        /// <summary>Statement Verified Update. Returns false with the webform's message when a check fails.</summary>
        Task<(bool Success, string Message)> CreateVerification(DepositStatementVerifyRequestDto request, long userId);
    }
}