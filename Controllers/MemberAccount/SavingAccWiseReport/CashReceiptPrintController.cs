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
    public class CashReceiptPrintController : ControllerBase
    {
        private const string ReportName = "CashReceiptPrint";
        private const string DetailReportName = "CashReceiptDetail";
        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/CashReceiptPrint.cshtml";

        // true  = A4 bill uses the common report header (same as every other report and View Details)
        // false = A4 bill keeps its own custom header band
        private const bool UseCommonHeaderForBill = true;

        private static readonly PageSizeSetting A4Page = PageSizeSetting.A4Portrait;

        private readonly ICashReceiptPrint _cashReceiptService;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<CashReceiptPrintController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        public CashReceiptPrintController(
            ICashReceiptPrint cashReceiptService,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<CashReceiptPrintController> logger,
            IReportFileResponse reportFileResponse)
        {
            _cashReceiptService = cashReceiptService;
            _headers = headers;
            _jsReportService = jsReportService;
            _dataCache = dataCache;
            _logger = logger;
            _reportFileResponse = reportFileResponse;
        }

        /// <summary>
        /// The POS bill is one tall receipt (two stacked copies). A fixed page height pushed it to
        /// page 2 and left page 1 empty, so the page is sized from the number of particulars.
        /// </summary>
        private static PageSizeSetting PosPageFor(int rowCount)
        {
            const int copies = 2;                                  // POS always prints the double layout
            const double headerAndMarginsMm = 70;                  // own header band + top margin
            const double perCopyFixedMm = 90;                      // title, member box, grid header, total, words, signature
            const double perRowMm = 7;                             // one particulars row (allows one wrapped line)
            const double cutAndFooterMm = 35;                      // cut line between copies + footer band + safety

            var heightMm = headerAndMarginsMm
                         + copies * (perCopyFixedMm + perRowMm * Math.Max(1, rowCount))
                         + cutAndFooterMm;

            heightMm = Math.Ceiling(heightMm / 10.0) * 10;         // round up to 10 mm

            return PageSizeSetting.Custom(80, heightMm, PageUnit.mm, landscape: false);
        }

        [HttpPost]
        public async Task<IActionResult> GenerateReport(
            [FromBody] CashReceiptPrintRequest request,
            [FromQuery] string format = "VIEW",
            [FromQuery] string action = "bill",
            CancellationToken ct = default)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
                    return Unauthorized(new { success = false, StatusCode = 401, message = "Unauthorized" });

                if (request == null || !ModelState.IsValid)
                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

                if (request.BillId <= 0 && string.IsNullOrWhiteSpace(request.BillNo))
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select a Bill No. first." });

                // Which button was pressed: ?action=detail (View Details) or ?action=bill (View Bill)
                var isDetail = string.Equals(action, "detail", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(request.ViewType, "Detail", StringComparison.OrdinalIgnoreCase);

                // ViewType = "Single" / "Double" is the number of copies on the bill
                if (string.Equals(request.ViewType, "Single", StringComparison.OrdinalIgnoreCase))
                    request.PrintType = "Single";
                else if (string.Equals(request.ViewType, "Double", StringComparison.OrdinalIgnoreCase))
                    request.PrintType = "Double";

                var isNepali = !isDetail && string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(request.FromDate))
                    return BadRequest(new { success = false, StatusCode = 400, message = "From Date is required" });

                if (isDetail && string.IsNullOrWhiteSpace(request.ToDate))
                    return BadRequest(new { success = false, StatusCode = 400, message = "To Date is required" });

                var upperFormat = format.ToUpperInvariant();

                // Bill and Detail must never share a cache entry
                var mode = isDetail ? "Detail" : "Bill";
                var exportName = isDetail ? DetailReportName : ReportName;

                // ── 1. data first: the POS page height depends on the number of rows ──
                var dataKey = ReportCacheKey.ForData(
                    request, $"{ReportName}{mode}", userIdClaim, nameof(request.PrintType));

                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = isDetail
                        ? await _cashReceiptService.GetDetailAsync(request)
                        : await _cashReceiptService.GetBillAsync(request);

                    // Bill: the SP returns MemberId "-" only when it found no bill at all.
                    // A found bill with no particulars is still printed (as the webform does).
                    var memberMissing = string.IsNullOrWhiteSpace(loaded.MemberId) || loaded.MemberId.Trim() == "-";
                    var empty = isDetail
                        ? loaded.Rows.Count == 0
                        : loaded.Rows.Count == 0 && memberMissing;

                    return empty ? null : loaded;
                }, ct);

                if (data == null)
                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

                // ── 2. page size ──
                var page = !isDetail && request.PrintOnPos ? PosPageFor(data.Rows.Count) : A4Page;

                var reportKey =
                    $"{dataKey}_{mode}_{request.PrintType}_{request.PrintOnPos}_{(isNepali ? "NP" : "EN")}_{page.CacheTag}_{page.HeightMm}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, exportName, pdfView: false,
                    _jsReportService, _reportFileResponse, _logger, page, ct);
                if (cached != null) return cached;

                // ── 3. render ──
                // company header for the common report header (and for the POS bill's own header)
                var headerData = await _headers.GetAsync("", ct, nepali: isNepali);

                // "HeaderDataSet" = the common header drawn by the sheet itself.
                // The narrow POS bill (80 mm) keeps its own compact header ("ReceiptHeader").
                var useCommonHeader = isDetail || (UseCommonHeaderForBill && !request.PrintOnPos);
                var headerKey = useCommonHeader ? "HeaderDataSet" : "ReceiptHeader";

                var reportData = new Dictionary<string, object>
                {
                    { "Data", data },
                    { "Request", request },
                    { headerKey, headerData },
                    { "Format", upperFormat },
                    { "IsNepali", isNepali },
                    { "IsDetail", isDetail },
                    { "UseCommonHeader", useCommonHeader },
                    { "PageSetting", page }
                };

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: ViewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, exportName, pdfView: false,
                    totalRecords: Math.Max(1, data.Rows.Count),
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