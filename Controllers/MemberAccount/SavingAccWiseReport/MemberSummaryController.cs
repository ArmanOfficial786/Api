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
    public class MemberSummaryController : ControllerBase
    {
        private const string ReportName = "MemberSummaryReport";

        private readonly IMemberSummary _memberSummaryService;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<MemberSummaryController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        // wider than before: nine amount columns with totals up to 269,314,353.19 must not be clipped
        private static readonly PageSizeSetting NPageSetting =
            PageSizeSetting.Custom(300, 297, PageUnit.mm, landscape: false);
        private static readonly PageSizeSetting VPageSetting =
            PageSizeSetting.Custom(300, 297, PageUnit.mm, landscape: true);

        public MemberSummaryController(
            IMemberSummary memberSummaryService,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<MemberSummaryController> logger,
            IReportFileResponse reportFileResponse)
        {
            _memberSummaryService = memberSummaryService;
            _headers = headers;
            _jsReportService = jsReportService;
            _dataCache = dataCache;
            _logger = logger;
            _reportFileResponse = reportFileResponse;
        }

        [HttpPost]
        public async Task<IActionResult> GenerateReport(
            [FromBody] MemberSummaryRequest request,
            [FromQuery] string format = "VIEW",
            CancellationToken ct = default)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
                    return NotFound(new { success = false, StatusCode = 401, message = "Unauthorized" });

                if (request == null)
                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

                if (string.IsNullOrEmpty(request.TillDate) || request.TillDate == "-1")
                    return BadRequest(new { success = false, StatusCode = 400, message = "Till Date is required" });

                // webform: at least one office must be ticked, whatever "Same Company Name" says
                if (string.IsNullOrWhiteSpace(request.BranchIds))
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select Branch Name" });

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

                var branchIdForHeader = !request.SameCompanyName
                    && !string.IsNullOrEmpty(request.BranchIds)
                    && request.BranchIds != "-1"
                    && !request.BranchIds.Contains(',')
                        ? request.BranchIds
                        : "";

                var headerTask = _headers.GetAsync(branchIdForHeader, ct);
                var dataTask = _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = await _memberSummaryService.GetMemberSummaryReport(request);
                    if (loaded == null || loaded.Rows == null || !loaded.Rows.Any())
                        return null;
                    return loaded;
                }, ct);
                await Task.WhenAll(headerTask, dataTask);

                var data = await dataTask;
                if (data == null)
                    return NotFound(new { success = false, StatusCode = 400, message = "No data found" });

                // sorts a COPY: the cached list is shared between requests
                var rows = ReportSorter.Sort(data.Rows, request.OrderBy);

                var reportData = new Dictionary<string, object>
                {
                    { "Rows", rows },
                    { "TotalRecords", rows.Count },
                    { "TotalShareAmount", data.TotalShareAmount },
                    { "TotalSaving", data.TotalSaving },
                    { "TotalLoan", data.TotalLoan },
                    { "GrandTotal", data.GrandTotal },
                    { "SavingTypeTotals", data.SavingTypeTotals },
                    { "HeaderDataSet", await headerTask },
                    { "TillDate", request.TillDate },
                    // webform: the names of the ticked offices (or "All"), never replaced by "Same Company"
                    { "BranchName", string.IsNullOrWhiteSpace(request.BranchName) ? "All" : request.BranchName },
                    { "CollectionCenter", request.CollectionCenterId ?? "All" },
                    { "MemberGroup", request.MemberGroupId ?? "All" },
                    { "EnableCollectionCenterGroup", request.EnableCollectionCenterGroup },
                    { "EnableMemberGroupGroup", request.EnableMemberGroupGroup },
                    { "VisualReport", request.VisualReport },
                    { "Format", upperFormat },
                    { "PageSetting", page }
                };

                string viewPath = request.VisualReport
                    ? "Views/VisualReport/AccountOperation/VMemberSummaryReport.cshtml"
                    : "Views/Report/MemberAC/SavingAcWiseReport/MemberSummary.cshtml";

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