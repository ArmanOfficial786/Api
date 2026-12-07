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
    public class RegularSavingDueInstallmentController : ControllerBase
    {
        private const string ReportName = "RegularSavingDueInstallmentReport";
        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/RegularSavingDueInstallment.cshtml";

        private static readonly PageSizeSetting NPageSetting = PageSizeSetting.A4Portrait;

        private readonly IRegularSavingDueInstallment _repository;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<RegularSavingDueInstallmentController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        public RegularSavingDueInstallmentController(
            IRegularSavingDueInstallment repository,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<RegularSavingDueInstallmentController> logger,
            IReportFileResponse reportFileResponse)
        {
            _repository = repository;
            _headers = headers;
            _jsReportService = jsReportService;
            _dataCache = dataCache;
            _logger = logger;
            _reportFileResponse = reportFileResponse;
        }

        [HttpPost]
        public async Task<IActionResult> GenerateReport(
            [FromBody] RegularSavingDueInstallmentRequest request,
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

                NormalizeFilters(request);

                // webform validation messages
                if (string.IsNullOrWhiteSpace(request.BranchSelected))
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select Branch Name" });
                if (string.IsNullOrWhiteSpace(request.TillDate) || request.TillDate == "-1")
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select Till Date" });

                var upperFormat = format.ToUpperInvariant();

                var dataKey   = ReportCacheKey.ForData(request.WithoutOrder(), ReportName, userIdClaim, nameof(request.VisualReport));
                var reportKey = $"{dataKey}_{request.OrderKey}_{NPageSetting.CacheTag}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    _jsReportService, _reportFileResponse, _logger, NPageSetting, ct);
                if (cached != null) return cached;

                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = await _repository.GetRegularSavingDueInstallmentAsync(request);
                    return loaded == null || loaded.Count == 0 ? null : loaded;
                }, ct);

                if (data == null)
                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

                var rows = ReportSorter.Sort(data, request.OrderBy);

                // this webform page has no "Same Company Name" option: always the company header
                var headerData = await _headers.GetAsync("", ct);

                var reportData = new Dictionary<string, object>
                {
                    { "Rows", rows },
                    { "Request", request },
                    { "HeaderDataSet", headerData },
                    { "Format", upperFormat },
                    { "PageSetting", NPageSetting }
                };

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: ViewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    totalRecords: rows.Count,
                    _jsReportService, _reportFileResponse, _logger, NPageSetting, ct);
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new { success = false, StatusCode = 400, message = exception.Message });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error generating {Report} report", ReportName);
                return StatusCode(500, new { message = exception.Message, inner = exception.InnerException?.Message });
            }
        }

        private static void NormalizeFilters(RegularSavingDueInstallmentRequest request)
        {
            if (request.DepositTypeId <= 0) request.DepositTypeId = -1;
            if (request.DepositMethodTypeId <= 0) request.DepositMethodTypeId = -1;
            if (request.CollectorId <= 0) request.CollectorId = -1;

            request.BranchSelected = (request.BranchSelected ?? string.Empty).Replace(" ", "");
            request.InstallmentAmount = (request.InstallmentAmount ?? string.Empty).Trim();
        }
    }
}