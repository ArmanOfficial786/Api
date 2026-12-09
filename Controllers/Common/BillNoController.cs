using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;

namespace NexgenCosysReport.Controllers.Common
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BillNoController : ControllerBase
    {
        private readonly IBillNo _billNoRepository;
        private readonly ILogger<BillNoController> _logger;

        public BillNoController(IBillNo billNoRepository, ILogger<BillNoController> logger)
        {
            _billNoRepository = billNoRepository;
            _logger = logger;
        }

        // GET api/BillNo/list
        [HttpGet("list")]
        public async Task<ActionResult<GeneralResponse<List<BillNoOptionResponse>>>> GetBillNoList(
            CancellationToken cancellationToken)
        {
            try
            {
                var rows = await _billNoRepository.GetBillNoListAsync(cancellationToken);

                return Ok(new GeneralResponse<List<BillNoOptionResponse>>
                {
                    isValid = true,
                    statusCode = 200,
                    message = null,
                    data = rows
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching bill numbers");
                return StatusCode(500, new GeneralResponse<List<BillNoOptionResponse>>
                {
                    isValid = false,
                    statusCode = 500,
                    message = "An unexpected error occurred while fetching bill numbers."
                });
            }
        }
    }
}