using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using System.Security.Claims;

namespace NexgenCosysReport.Controllers.Common
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DepositStatementVerifyController : ControllerBase
    {
        private const string WrongAccountMessage = "Please Enter Correct Account No";

        private readonly IDepositStatementVerification _repository;
        private readonly ILogger<DepositStatementVerifyController> _logger;

        public DepositStatementVerifyController(
            IDepositStatementVerification repository,
            ILogger<DepositStatementVerifyController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        /// <summary>The "Passbook Verified Till" line (webform: btnViewReport_Click).</summary>
        [HttpGet("Status/{mamAccountOpeningId:long}")]
        public async Task<ActionResult<GeneralResponse<VerificationStatusDto>>> GetVerificationStatus(long mamAccountOpeningId)
        {
            try
            {
                var status = await _repository.GetVerificationStatus(mamAccountOpeningId);

                return status == null
                    ? StatusCode(StatusCodes.Status404NotFound, Reply(StatusCodes.Status404NotFound, WrongAccountMessage))
                    : Ok(Reply(StatusCodes.Status200OK, "Verification status retrieved successfully", status));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting verification status for account opening: {MamAccountOpeningId}", mamAccountOpeningId);
                return StatusCode(StatusCodes.Status500InternalServerError, Reply(StatusCodes.Status500InternalServerError, ex.Message));
            }
        }

        /// <summary>Statement Verified Update button (webform: btnStatementVerify_Click).</summary>
        [HttpPost("Verify")]
        public async Task<ActionResult<GeneralResponse<VerificationStatusDto>>> VerifyStatement(
            [FromBody] DepositStatementVerifyRequestDto request)
        {
            try
            {
                // the logged-in user is recorded as CreatedBy
                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!long.TryParse(userIdClaim, out var userId))
                    return StatusCode(StatusCodes.Status401Unauthorized, Reply(StatusCodes.Status401Unauthorized, "User not authenticated"));

                // webform: "Statement Verified Till" is a required field
                if (request == null || string.IsNullOrEmpty(request.VerifiedToDateOnBs) || request.VerifiedToDateOnBs == "-1")
                    return StatusCode(StatusCodes.Status400BadRequest, Reply(StatusCodes.Status400BadRequest, "Verification date is required"));

                // webform: the account must exist and match the account number shown on screen
                var accountNo = await _repository.GetAccountNo(request.MamAccountOpeningId);
                if (accountNo == null || accountNo != request.AccountNo)
                    return StatusCode(StatusCodes.Status400BadRequest, Reply(StatusCodes.Status400BadRequest, WrongAccountMessage));

                var (success, message) = await _repository.CreateVerification(request, userId);
                if (!success)
                    return StatusCode(StatusCodes.Status400BadRequest, Reply(StatusCodes.Status400BadRequest, message));

                // webform: after saving, the "Passbook Verified Till" line is refreshed
                var status = await _repository.GetVerificationStatus(request.MamAccountOpeningId);
                return Ok(Reply(StatusCodes.Status200OK, message, status));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepositStatement verification failed");
                return StatusCode(StatusCodes.Status500InternalServerError, Reply(StatusCodes.Status500InternalServerError, ex.Message));
            }
        }

        private static GeneralResponse<VerificationStatusDto> Reply(int statusCode, string message, VerificationStatusDto? data = null) => new()
        {
            isValid = statusCode == StatusCodes.Status200OK,
            statusCode = statusCode,
            message = message,
            data = data
        };
    }
}