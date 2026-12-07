using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.ReportDtos;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ReportInterface;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Utils.Caching;
using NexgenCosysReport.Utils.Report;
using System.Security.Claims;

namespace NexgenCosysReport.Controllers.MemberAccount.SavingAccWiseReport
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SavingTypeWiseIndividualBalanceController : ControllerBase
    {
        private const string ReportName = "SavingTypeWiseIndividualBalance";
        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/SavingTypeWiseIndividualBalance.cshtml";

        private static readonly PageSizeSetting PageSetting = PageSizeSetting.A4Portrait;

        private readonly ISavingTypeWiseIndividualBalance _savingTypeService;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<SavingTypeWiseIndividualBalanceController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        public SavingTypeWiseIndividualBalanceController(
            ISavingTypeWiseIndividualBalance savingTypeService,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<SavingTypeWiseIndividualBalanceController> logger,
            IReportFileResponse reportFileResponse)
        {
            _savingTypeService = savingTypeService;
            _headers = headers;
            _jsReportService = jsReportService;
            _dataCache = dataCache;
            _logger = logger;
            _reportFileResponse = reportFileResponse;
        }

        [HttpPost]
        public async Task<IActionResult> GenerateReport(
            [FromBody] SavingTypeWiseIndividualBalanceRequest request,
            [FromQuery] string format = "VIEW",
            CancellationToken ct = default)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
                    return Unauthorized(new { success = false, StatusCode = 401, message = "Unauthorized" });

                if (request == null || !ModelState.IsValid)
                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

                var upperFormat = format.ToUpperInvariant();

                var dataKey = ReportCacheKey.ForData(
                    request, ReportName, userIdClaim, nameof(request.VisualReport));
                var reportKey = $"{dataKey}_{PageSetting.CacheTag}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, ReportName, pdfView: false,
                    _jsReportService, _reportFileResponse, _logger, PageSetting, ct);
                if (cached != null) return cached;

                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = await _savingTypeService.GetSavingTypeWiseIndividualBalance(request);
                    if (loaded == null || loaded.Rows == null || !loaded.Rows.Any())
                        return null;
                    return loaded;
                }, ct);

                if (data == null)
                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

                // Office header only when exactly one branch is selected
                var branchIdForHeader = !request.SameCompanyName
                    && !string.IsNullOrEmpty(request.BranchId)
                    && request.BranchId != "-1"
                    && request.BranchId != "0"
                    && !request.BranchId.Contains(',')
                        ? request.BranchId
                        : "";

                var headerData = await _headers.GetAsync(branchIdForHeader, ct, nepali: false);

                var reportData = new Dictionary<string, object>
                {
                    { "Rows", data.Rows },
                    { "Request", request },
                    { "HeaderDataSet", headerData },
                    { "Format", upperFormat },
                    { "PageSetting", PageSetting }
                };

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: ViewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, ReportName, pdfView: false,
                    totalRecords: data.Rows.Count,
                    _jsReportService, _reportFileResponse, _logger, PageSetting, ct);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { success = false, StatusCode = 400, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating {Report} report", ReportName);
                return StatusCode(500, new { message = ex.Message, inner = ex.InnerException?.Message });
            }
        }
    }
}