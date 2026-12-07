using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.RequestDtos.Common;
using NexgenCosysReport.Inteface.ServiceInterface.Common;

namespace NexgenCosysReport.Controllers.Common
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DepositeMethodTypeController : ControllerBase
    {
        private readonly ILogger<DepositeMethodTypeController> _logger;
        private readonly IDepositeMethodType _depositeMethodTypeService;

        public DepositeMethodTypeController(
            ILogger<DepositeMethodTypeController> logger,
            IDepositeMethodType depositeMethodTypeService)
        {
            _logger = logger;
            _depositeMethodTypeService = depositeMethodTypeService;
        }

        [HttpGet("getDepositeMethodType")]
        public async Task<ActionResult<GeneralResponse<List<DepositeMethodTypeResponse>>>> GetAllDepositeMethodType()
        {
            var response = new GeneralResponse<List<DepositeMethodTypeResponse>>();

            try
            {
                var depositeMethodTypes = await _depositeMethodTypeService.GetAllDepositeMethodType();

                if (depositeMethodTypes.Count == 0)
                {
                    response.isValid = false;
                    response.statusCode = StatusCodes.Status404NotFound;
                    response.message = "No Deposite Method Type Found";
                    response.data = depositeMethodTypes;
                    return NotFound(response);
                }

                response.isValid = true;
                response.statusCode = StatusCodes.Status200OK;
                response.data = depositeMethodTypes;
                return Ok(response);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error loading deposite method types");

                response.isValid = false;
                response.statusCode = StatusCodes.Status500InternalServerError;
                response.message = exception.InnerException?.Message ?? exception.Message;
                return StatusCode(StatusCodes.Status500InternalServerError, response);
            }
        }
    }
}