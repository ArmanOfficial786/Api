////using Microsoft.AspNetCore.Authorization;
////using Microsoft.AspNetCore.Mvc;
////using NexgenCosysReport.Dtos.ReportDtos;
////using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
////using NexgenCosysReport.Inteface.ReportInterface;
////using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
////using NexgenCosysReport.Utils.Caching;
////using NexgenCosysReport.Utils.Enum;
////using NexgenCosysReport.Utils.Report;
////using System.Security.Claims;

////namespace NexgenCosysReport.Controllers.MemberAccount.SavingAccWiseReport
////{
////    [ApiController]
////    [Route("api/[controller]")]
////    [Authorize]
////    public class CashReceiptPrintController : ControllerBase
////    {
////        private const string ReportName = "CashReceiptPrint";
////        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/CashReceiptPrint.cshtml";

////        private static readonly PageSizeSetting A4Page = PageSizeSetting.A4Portrait;
////        private static readonly PageSizeSetting PosPage =
////            PageSizeSetting.Custom(80, 200, PageUnit.mm, landscape: false);

////        private readonly ICashReceiptPrint _cashReceiptService;
////        private readonly IReportHeaderProvider _headers;
////        private readonly IJsReportService _jsReportService;
////        private readonly IReportDataCache _dataCache;
////        private readonly ILogger<CashReceiptPrintController> _logger;
////        private readonly IReportFileResponse _reportFileResponse;

////        public CashReceiptPrintController(
////            ICashReceiptPrint cashReceiptService,
////            IReportHeaderProvider headers,
////            IJsReportService jsReportService,
////            IReportDataCache dataCache,
////            ILogger<CashReceiptPrintController> logger,
////            IReportFileResponse reportFileResponse)
////        {
////            _cashReceiptService = cashReceiptService;
////            _headers = headers;
////            _jsReportService = jsReportService;
////            _dataCache = dataCache;
////            _logger = logger;
////            _reportFileResponse = reportFileResponse;
////        }

////        [HttpPost]
////        public async Task<IActionResult> GenerateReport(
////            [FromBody] CashReceiptPrintRequest request,
////            [FromQuery] string format = "VIEW",
////            CancellationToken ct = default)
////        {
////            try
////            {
////                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
////                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
////                    return Unauthorized(new { success = false, StatusCode = 401, message = "Unauthorized" });

////                if (request == null || !ModelState.IsValid)
////                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

////                // WebForms: "Please select a Bill No. first."
////                if (request.BillId <= 0)
////                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select a Bill No. first." });

////                var isDetail = string.Equals(request.ViewType, "Detail", StringComparison.OrdinalIgnoreCase);
////                var isNepali = string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);

////                if (string.IsNullOrWhiteSpace(request.FromDate))
////                    return BadRequest(new { success = false, StatusCode = 400, message = "From Date is required" });

////                if (isDetail && string.IsNullOrWhiteSpace(request.ToDate))
////                    return BadRequest(new { success = false, StatusCode = 400, message = "To Date is required" });

////                var upperFormat = format.ToUpperInvariant();
////                var page = !isDetail && request.PrintOnPos ? PosPage : A4Page;

////                var dataKey = ReportCacheKey.ForData(
////                    request, ReportName, userIdClaim, nameof(request.PrintType));
////                var reportKey = $"{dataKey}_{request.PrintType}_{request.PrintOnPos}_{page.CacheTag}";

////                var cached = await ReportExportHelper.TryServeAsync(
////                    reportKey, upperFormat, ReportName, pdfView: false,
////                    _jsReportService, _reportFileResponse, _logger, page, ct);
////                if (cached != null) return cached;

////                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
////                {
////                    var loaded = isDetail
////                        ? await _cashReceiptService.GetDetailAsync(request)
////                        : await _cashReceiptService.GetBillAsync(request);

////                    var empty = loaded.Rows.Count == 0 && string.IsNullOrWhiteSpace(loaded.MemberId);
////                    return empty ? null : loaded;
////                }, ct);

////                if (data == null)
////                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

////                // The WebForms receipts and the detail report are created without a branch: company header
////                var headerData = await _headers.GetAsync("", ct, nepali: isNepali);

////                var reportData = new Dictionary<string, object>
////                {
////                    { "Data", data },
////                    { "Request", request },
////                    { "HeaderDataSet", headerData },
////                    { "Format", upperFormat },
////                    { "IsNepali", isNepali },
////                    { "IsDetail", isDetail },
////                    { "PageSetting", page }
////                };

////                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
////                    reportKey: reportKey,
////                    reportPath: ViewPath,
////                    data: reportData, ct: ct);

////                return await ReportExportHelper.CompleteAsync(
////                    html, reportKey, upperFormat, ReportName, pdfView: false,
////                    totalRecords: Math.Max(1, data.Rows.Count),
////                    _jsReportService, _reportFileResponse, _logger, page, ct);
////            }
////            catch (ArgumentException ex)
////            {
////                return BadRequest(new { success = false, StatusCode = 400, message = ex.Message });
////            }
////            catch (Exception ex)
////            {
////                _logger.LogError(ex, "Error generating {Report} report", ReportName);
////                return StatusCode(500, new { message = ex.Message, inner = ex.InnerException?.Message });
////            }
////        }
////    }
////}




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
//    public class CashReceiptPrintController : ControllerBase
//    {
//        private const string ReportName = "CashReceiptPrint";
//        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/CashReceiptPrint.cshtml";

//        private static readonly PageSizeSetting A4Page = PageSizeSetting.A4Portrait;
//        private static readonly PageSizeSetting PosPage =
//            PageSizeSetting.Custom(80, 200, PageUnit.mm, landscape: false);

//        private readonly ICashReceiptPrint _cashReceiptService;
//        private readonly IReportHeaderProvider _headers;
//        private readonly IJsReportService _jsReportService;
//        private readonly IReportDataCache _dataCache;
//        private readonly ILogger<CashReceiptPrintController> _logger;
//        private readonly IReportFileResponse _reportFileResponse;

//        public CashReceiptPrintController(
//            ICashReceiptPrint cashReceiptService,
//            IReportHeaderProvider headers,
//            IJsReportService jsReportService,
//            IReportDataCache dataCache,
//            ILogger<CashReceiptPrintController> logger,
//            IReportFileResponse reportFileResponse)
//        {
//            _cashReceiptService = cashReceiptService;
//            _headers = headers;
//            _jsReportService = jsReportService;
//            _dataCache = dataCache;
//            _logger = logger;
//            _reportFileResponse = reportFileResponse;
//        }

//        [HttpPost]
//        public async Task<IActionResult> GenerateReport(
//            [FromBody] CashReceiptPrintRequest request,
//            [FromQuery] string format = "VIEW",
//            CancellationToken ct = default)
//        {
//            try
//            {
//                var userIdClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
//                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out _))
//                    return Unauthorized(new { success = false, StatusCode = 401, message = "Unauthorized" });

//                if (request == null || !ModelState.IsValid)
//                    return BadRequest(new { success = false, StatusCode = 400, message = "Invalid request" });

//                if (request.BillId <= 0 && string.IsNullOrWhiteSpace(request.BillNo))
//                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select a Bill No. first." });

//                var isDetail = string.Equals(request.ViewType, "Detail", StringComparison.OrdinalIgnoreCase);
//                var isNepali = !isDetail && string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);

//                if (string.IsNullOrWhiteSpace(request.FromDate))
//                    return BadRequest(new { success = false, StatusCode = 400, message = "From Date is required" });

//                if (isDetail && string.IsNullOrWhiteSpace(request.ToDate))
//                    return BadRequest(new { success = false, StatusCode = 400, message = "To Date is required" });

//                var upperFormat = format.ToUpperInvariant();
//                var page = !isDetail && request.PrintOnPos ? PosPage : A4Page;

//                var dataKey = ReportCacheKey.ForData(
//                    request, ReportName, userIdClaim, nameof(request.PrintType));
//                var reportKey = $"{dataKey}_{request.PrintType}_{request.PrintOnPos}_{page.CacheTag}";

//                var cached = await ReportExportHelper.TryServeAsync(
//                    reportKey, upperFormat, ReportName, pdfView: false,
//                    _jsReportService, _reportFileResponse, _logger, page, ct);
//                if (cached != null) return cached;

//                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
//                {
//                    var loaded = isDetail
//                        ? await _cashReceiptService.GetDetailAsync(request)
//                        : await _cashReceiptService.GetBillAsync(request);

//                    var empty = loaded.Rows.Count == 0 && string.IsNullOrWhiteSpace(loaded.MemberId);
//                    return loaded.Rows.Count == 0 ? null : loaded;
//                }, ct);

//                if (data == null)
//                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

//                var headerData = await _headers.GetAsync("", ct, nepali: isNepali);
//                var headerKey = isDetail ? "HeaderDataSet" : "ReceiptHeader";

//                var reportData = new Dictionary<string, object>
//                {
//                    { "Data", data },
//                    { "Request", request },
//                    { headerKey, headerData },
//                    { "Format", upperFormat },
//                    { "IsNepali", isNepali },
//                    { "IsDetail", isDetail },
//                    { "PageSetting", page }
//                };

//                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
//                    reportKey: reportKey,
//                    reportPath: ViewPath,
//                    data: reportData, ct: ct);

//                return await ReportExportHelper.CompleteAsync(
//                    html, reportKey, upperFormat, ReportName, pdfView: false,
//                    totalRecords: Math.Max(1, data.Rows.Count),
//                    _jsReportService, _reportFileResponse, _logger, page, ct);
//            }
//            catch (ArgumentException ex)
//            {
//                return BadRequest(new { success = false, StatusCode = 400, message = ex.Message });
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
    public class CashReceiptPrintController : ControllerBase
    {
        private const string ReportName = "CashReceiptPrint";
        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/CashReceiptPrint.cshtml";

        private static readonly PageSizeSetting A4Page = PageSizeSetting.A4Portrait;
        private static readonly PageSizeSetting PosPage =
            PageSizeSetting.Custom(80, 200, PageUnit.mm, landscape: false);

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

        [HttpPost]
        public async Task<IActionResult> GenerateReport(
            [FromBody] CashReceiptPrintRequest request,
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

                if (request.BillId <= 0 && string.IsNullOrWhiteSpace(request.BillNo))
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select a Bill No. first." });

                // The UI sends viewType = "Single"/"Double" for the copies option: take it as PrintType
                if (string.Equals(request.ViewType, "Single", StringComparison.OrdinalIgnoreCase))
                    request.PrintType = "Single";
                else if (string.Equals(request.ViewType, "Double", StringComparison.OrdinalIgnoreCase))
                    request.PrintType = "Double";

                var isDetail = string.Equals(request.ViewType, "Detail", StringComparison.OrdinalIgnoreCase);
                var isNepali = !isDetail && string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(request.FromDate))
                    return BadRequest(new { success = false, StatusCode = 400, message = "From Date is required" });

                if (isDetail && string.IsNullOrWhiteSpace(request.ToDate))
                    return BadRequest(new { success = false, StatusCode = 400, message = "To Date is required" });

                var upperFormat = format.ToUpperInvariant();
                var page = !isDetail && request.PrintOnPos ? PosPage : A4Page;

                var dataKey = ReportCacheKey.ForData(
                    request, ReportName, userIdClaim, nameof(request.PrintType));
                var reportKey = $"{dataKey}_{request.PrintType}_{request.PrintOnPos}_{page.CacheTag}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, ReportName, pdfView: false,
                    _jsReportService, _reportFileResponse, _logger, page, ct);
                if (cached != null) return cached;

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

                var headerData = await _headers.GetAsync("", ct, nepali: isNepali);
                var headerKey = isDetail ? "HeaderDataSet" : "ReceiptHeader";

                var reportData = new Dictionary<string, object>
                {
                    { "Data", data },
                    { "Request", request },
                    { headerKey, headerData },
                    { "Format", upperFormat },
                    { "IsNepali", isNepali },
                    { "IsDetail", isDetail },
                    { "PageSetting", page }
                };

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: ViewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, ReportName, pdfView: false,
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