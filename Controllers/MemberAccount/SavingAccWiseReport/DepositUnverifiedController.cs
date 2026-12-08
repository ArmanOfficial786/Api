//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using NexgenCosysReport.Dtos.ReportDtos;
//using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
//using NexgenCosysReport.Inteface.ReportInterface;
//using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
//using NexgenCosysReport.Utils.Caching;
//using NexgenCosysReport.Utils.Enum;
//using NexgenCosysReport.Utils.Report;
//using System.Security.Claims;

//namespace NexgenCosysReport.Controllers.MemberAccount.SavingAccWiseReport
//{
//    [ApiController]
//    [Route("api/[controller]")]
//    [Authorize]
//    public class DepositUnverifiedController : ControllerBase
//    {
//        private const string ReportName = "DepositUnverified";

//        private readonly IDepositUnverified _depositService;
//        private readonly IReportHeaderProvider _headers;
//        private readonly IJsReportService _jsReportService;
//        private readonly IReportDataCache _dataCache;
//        private readonly ILogger<DepositUnverifiedController> _logger;
//        private readonly IReportFileResponse _reportFileResponse;

//        private static readonly PageSizeSetting NPageSetting = PageSizeSetting.A4Portrait;
//        private static readonly PageSizeSetting VPageSetting =
//            PageSizeSetting.Custom(300, 297, PageUnit.mm, landscape: true);

//        public DepositUnverifiedController(
//            IDepositUnverified depositService,
//            IReportHeaderProvider headers,
//            IJsReportService jsReportService,
//            IReportDataCache dataCache,
//            ILogger<DepositUnverifiedController> logger,
//            IReportFileResponse reportFileResponse)
//        {
//            _depositService = depositService;
//            _headers = headers;
//            _jsReportService = jsReportService;
//            _dataCache = dataCache;
//            _logger = logger;
//            _reportFileResponse = reportFileResponse;
//        }

//        [HttpPost("GenerateReport")]
//        public async Task<IActionResult> GenerateReport(
//            [FromBody] DepositUnverifiedRequest request,
//            [FromQuery] string format = "VIEW",
//            CancellationToken ct = default)
//        {
//            try
//            {
//                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
//                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
//                    return NotFound(new { success = false, StatusCode = 401, message = "Unauthorized" });

//                if (request == null || !ModelState.IsValid)
//                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

//                var upperFormat = format.ToUpperInvariant();
//                var isVisual = request.VisualReport;
//                var page = isVisual ? VPageSetting : NPageSetting;

//                var dataKey = ReportCacheKey.ForData(
//                    request.WithoutOrder(), ReportName, userIdClaim, nameof(request.VisualReport));
//                var reportKey = $"{dataKey}_{(isVisual ? "VISUAL" : "NORMAL")}_{request.OrderKey}_{page.CacheTag}";

//                var cached = await ReportExportHelper.TryServeAsync(
//                    reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
//                    _jsReportService, _reportFileResponse, _logger, page, ct);
//                if (cached != null) return cached;

//                var headerTask = _headers.GetAsync(null, ct);
//                var dataTask = _dataCache.GetOrLoadAsync(dataKey, async () =>
//                {
//                    var loaded = await _depositService.GetDepositUnverified(request);
//                    if (loaded == null || loaded.Rows == null || !loaded.Rows.Any())
//                        return null;
//                    return loaded;
//                }, ct);
//                await Task.WhenAll(headerTask, dataTask);

//                var data = await dataTask;
//                if (data == null)
//                    return NotFound(new { success = false, StatusCode = 400, message = "No data found" });

//                // sorts a COPY: the cached list is shared between requests
//                var rows = ReportSorter.Sort(data.Rows, request.OrderBy);

//                var reportData = new Dictionary<string, object>
//                {
//                    { "Rows", rows },
//                    { "TotalRecords", rows.Count },
//                    { "VerifiedCount", data.VerifiedCount },
//                    { "UnverifiedCount", data.UnverifiedCount },
//                    { "HeaderDataSet", await headerTask },
//                    { "FromDate", request.FromDate ?? "" },
//                    { "ToDate", request.ToDate ?? "" },
//                    { "BranchName", request.BranchName ?? "" },
//                    { "ReportType", request.ReportType ?? "" },
//                    { "VisualReport", request.VisualReport },
//                    { "Format", upperFormat },
//                    { "PageSetting", page }
//                };

//                string viewPath = request.VisualReport
//                    ? "Views/VisualReport/VDepositUnverifiedReport.cshtml"
//                    : "Views/Report/MemberAC/SavingAcWiseReport/DepositUnverified.cshtml";

//                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
//                    reportKey: reportKey,
//                    reportPath: viewPath,
//                    data: reportData, ct: ct);

//                return await ReportExportHelper.CompleteAsync(
//                    html, reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
//                    totalRecords: rows.Count,
//                    _jsReportService, _reportFileResponse, _logger, page, ct);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error generating {Report} report", ReportName);
//                return StatusCode(500, new { message = ex.Message, inner = ex.InnerException?.Message });
//            }
//        }
//    }
//}




using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexgenCosysReport.Dtos.ReportDtos;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ReportInterface;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Utils.Caching;
using NexgenCosysReport.Utils.Enum;
using NexgenCosysReport.Utils.Report;
using System.Security.Claims;

namespace NexgenCosysReport.Controllers.MemberAccount.SavingAccWiseReport
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DepositUnverifiedController : ControllerBase
    {
        private const string ReportName = "DepositUnverified";

        private readonly IDepositUnverified _depositService;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<DepositUnverifiedController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        private static readonly PageSizeSetting NPageSetting = PageSizeSetting.A4Portrait;
        private static readonly PageSizeSetting VPageSetting =
            PageSizeSetting.Custom(300, 297, PageUnit.mm, landscape: true);

        public DepositUnverifiedController(
            IDepositUnverified depositService,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<DepositUnverifiedController> logger,
            IReportFileResponse reportFileResponse)
        {
            _depositService = depositService;
            _headers = headers;
            _jsReportService = jsReportService;
            _dataCache = dataCache;
            _logger = logger;
            _reportFileResponse = reportFileResponse;
        }

        [HttpPost("GenerateReport")]
        public async Task<IActionResult> GenerateReport(
            [FromBody] DepositUnverifiedRequest request,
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
                var isVisual = request.VisualReport;
                var page = isVisual ? VPageSetting : NPageSetting;

                var dataKey = ReportCacheKey.ForData(
                    request.WithoutOrder(), ReportName, userIdClaim, nameof(request.VisualReport));
                var reportKey = $"{dataKey}_{(isVisual ? "VISUAL" : "NORMAL")}_{request.OrderKey}_{page.CacheTag}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    _jsReportService, _reportFileResponse, _logger, page, ct);
                if (cached != null) return cached;

                var headerTask = _headers.GetAsync(null, ct);
                var dataTask = _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = await _depositService.GetDepositUnverified(request);
                    if (loaded == null || loaded.Rows == null || !loaded.Rows.Any())
                        return null;
                    return loaded;
                }, ct);
                await Task.WhenAll(headerTask, dataTask);

                var data = await dataTask;
                if (data == null)
                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

                // sorts a COPY: the cached list is shared between requests
                var rows = ReportSorter.Sort(data.Rows, request.OrderBy);

                var reportData = new Dictionary<string, object>
                {
                    { "Rows", rows },
                    { "TotalRecords", rows.Count },
                    { "VerifiedCount", data.VerifiedCount },
                    { "UnverifiedCount", data.UnverifiedCount },
                    { "HeaderDataSet", await headerTask },
                    { "FromDate", request.FromDate ?? "" },
                    { "ToDate", request.ToDate ?? "" },
                    { "BranchName", request.BranchName ?? "" },
                    { "ReportType", request.ReportType ?? "" },
                    { "OrderBy", request.OrderBy ?? "" },
                    { "VisualReport", request.VisualReport },
                    { "Format", upperFormat },
                    { "PageSetting", page }
                };

                string viewPath = request.VisualReport
                    ? "Views/VisualReport/VDepositUnverifiedReport.cshtml"
                    : "Views/Report/MemberAC/SavingAcWiseReport/DepositUnverified.cshtml";

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: viewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    totalRecords: rows.Count,
                    _jsReportService, _reportFileResponse, _logger, page, ct);
            }
            catch (ArgumentException ex)
            {
                // wrong Member Id, no branch selected, invalid id list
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