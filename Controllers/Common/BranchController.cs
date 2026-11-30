using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;
using System.Security.Claims;

namespace NexgenCosysReport.Controllers.Common
{
    [ApiController]
    [Route("api/[controller]")]

    public class BranchController : ControllerBase
    {
        private readonly IBranch _branchService;
        private readonly ILogger<BranchController> _logger;

        public BranchController(IBranch branchService, ILogger<BranchController> logger)
        {
            _branchService = branchService;
            _logger = logger;
        }
        [HttpGet("GetAllBranches")]
        public async Task<ActionResult<GeneralResponse<List<BranchResponse>>>> GetAllBranches([FromQuery] long userId)
        {
            try
            {
                var response = new GeneralResponse<List<BranchResponse>>();
                long usmUserId = userId;
                var branches = await _branchService.GetCollectionBranch(usmUserId);

                if (!branches.Any())
                {
                    response.isValid = false;
                    response.statusCode = 400;
                    response.message = "No branches found";
                    return BadRequest(response);
                }


                response.isValid = true;
                response.statusCode = 200;
                response.data = branches;
                return Ok(response);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error fetching branches", ex);
            }
        }

        [HttpGet("GetCollectionBranch")]
        public async Task<ActionResult<GeneralResponse<List<BranchResponse>>>> GetUserBranches()
        {
            var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out var userId))
                return NotFound(new { success = false, StatusCode = 401, message = "Unauthorized" });
            try
            {

                var branches = await _branchService.GetCollectionBranch(userId);

                var response = new GeneralResponse<List<BranchResponse>>
                {
                    isValid = true,
                    statusCode = 200,
                    data = branches,

                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error fetching branches for userId: {userId}", ex);
            }
        }
    }
}
