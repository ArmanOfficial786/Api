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
//    public class SavingACWiseBalanceReportController : ControllerBase
//    {
//        private const string ReportName = "SavingACWiseBalanceReport";
//        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/SavingAcWiseBalance.cshtml";



//        private static readonly PageSizeSetting PageSetting =
//            PageSizeSetting.Custom(240, 297, PageUnit.mm, landscape: false);

//        private readonly ISavingAcWiseBalance _repository;
//        private readonly IReportHeaderProvider _headers;
//        private readonly IJsReportService _jsReportService;
//        private readonly IReportDataCache _dataCache;
//        private readonly ILogger<SavingACWiseBalanceReportController> _logger;
//        private readonly IReportFileResponse _reportFileResponse;

//        public SavingACWiseBalanceReportController(
//            ISavingAcWiseBalance repository,
//            IReportHeaderProvider headers,
//            IJsReportService jsReportService,
//            IReportDataCache dataCache,
//            ILogger<SavingACWiseBalanceReportController> logger,
//            IReportFileResponse reportFileResponse)
//        {
//            _repository = repository;
//            _headers = headers;
//            _jsReportService = jsReportService;
//            _dataCache = dataCache;
//            _logger = logger;
//            _reportFileResponse = reportFileResponse;
//        }

//        [HttpPost]
//        public async Task<IActionResult> GenerateReport(
//            [FromBody] SavingAcWiseBalanceRequest request,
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

//                NormalizeFilters(request);

//                if (string.IsNullOrWhiteSpace(request.BranchSelected))
//                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select Branch Name" });

//                var upperFormat = format.ToUpperInvariant();

//                var dataKey = ReportCacheKey.ForData(
//                    request, ReportName, userIdClaim, nameof(request.SameCompanyName));
//                var reportKey =
//                    $"{dataKey}_{request.EnableCollectionCenter}_{request.EnableGroup}_{request.SameCompanyName}_{PageSetting.CacheTag}";

//                var cached = await ReportExportHelper.TryServeAsync(
//                    reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
//                    _jsReportService, _reportFileResponse, _logger, PageSetting, ct);
//                if (cached != null) return cached;

//                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
//                {
//                    var loaded = await _repository.GetSavingAcWiseBalanceAsync(request);
//                    return loaded == null || loaded.Count == 0 ? null : loaded;
//                }, ct);

//                if (data == null)
//                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

//                // Office header only when exactly one branch is selected
//                var isSingleBranch = long.TryParse(request.BranchSelected, out var branchId) && branchId > 0;
//                var branchIdForHeader = !request.SameCompanyName && isSingleBranch
//                    ? branchId.ToString()
//                    : "";

//                var headerData = await _headers.GetAsync(branchIdForHeader, ct, nepali: false);

//                var reportData = new Dictionary<string, object>
//                {
//                    { "SavingAcWiseBalanceDataset", data },
//                    { "Request", request },
//                    { "HeaderDataSet", headerData },
//                    { "Format", upperFormat },
//                    { "IsNepali", false },
//                    { "PageSetting", PageSetting }
//                };

//                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
//                    reportKey: reportKey,
//                    reportPath: ViewPath,
//                    data: reportData, ct: ct);

//                return await ReportExportHelper.CompleteAsync(
//                    html, reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
//                    totalRecords: data.Count,
//                    _jsReportService, _reportFileResponse, _logger, PageSetting, ct);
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

//        private static void NormalizeFilters(SavingAcWiseBalanceRequest r)
//        {
//            if (r.DepositId <= 0) r.DepositId = -1;
//            if (r.CollectorId <= 0) r.CollectorId = -1;
//            if (r.MemberGroupId <= 0) r.MemberGroupId = -1;
//            if (r.CollectionCenterId <= 0) r.CollectionCenterId = -1;

//            r.BranchSelected = r.BranchSelected?.Replace(" ", "");
//            if (r.BranchSelected == "0") r.BranchSelected = "-1";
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
    public class SavingACWiseBalanceReportController : ControllerBase
    {
        private const string ReportName = "SavingACWiseBalanceReport";
        private const string ViewPath = "Views/Report/MemberAC/SavingAcWiseReport/SavingAcWiseBalance.cshtml";

        private static readonly PageSizeSetting PageSetting =
            PageSizeSetting.Custom(240, 297, PageUnit.mm, landscape: false);

        private readonly ISavingAcWiseBalance _repository;
        private readonly IReportHeaderProvider _headers;
        private readonly IJsReportService _jsReportService;
        private readonly IReportDataCache _dataCache;
        private readonly ILogger<SavingACWiseBalanceReportController> _logger;
        private readonly IReportFileResponse _reportFileResponse;

        public SavingACWiseBalanceReportController(
            ISavingAcWiseBalance repository,
            IReportHeaderProvider headers,
            IJsReportService jsReportService,
            IReportDataCache dataCache,
            ILogger<SavingACWiseBalanceReportController> logger,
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
            [FromBody] SavingAcWiseBalanceRequest request,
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

                if (string.IsNullOrWhiteSpace(request.BranchSelected))
                    return BadRequest(new { success = false, StatusCode = 400, message = "Please select Branch Name" });

                var upperFormat = format.ToUpperInvariant();

                // data cache ignores the sort order; the rendered report does not
                var dataKey = ReportCacheKey.ForData(
                    request.WithoutOrder(), ReportName, userIdClaim, nameof(request.SameCompanyName));
                var reportKey =
                    $"{dataKey}_{request.EnableCollectionCenter}_{request.EnableGroup}_{request.SameCompanyName}_{request.OrderKey}_{PageSetting.CacheTag}";

                var cached = await ReportExportHelper.TryServeAsync(
                    reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    _jsReportService, _reportFileResponse, _logger, PageSetting, ct);
                if (cached != null) return cached;

                var data = await _dataCache.GetOrLoadAsync(dataKey, async () =>
                {
                    var loaded = await _repository.GetSavingAcWiseBalanceAsync(request);
                    return loaded == null || loaded.Count == 0 ? null : loaded;
                }, ct);

                if (data == null)
                    return NotFound(new { success = false, StatusCode = 404, message = "No data found" });

                // sorts a COPY: the cached list is shared between requests
                var rows = ReportSorter.Sort(data, request.OrderBy);

                // Office header only when exactly one branch is selected
                var isSingleBranch = long.TryParse(request.BranchSelected, out var branchId) && branchId > 0;
                var branchIdForHeader = !request.SameCompanyName && isSingleBranch
                    ? branchId.ToString()
                    : "";

                var headerData = await _headers.GetAsync(branchIdForHeader, ct, nepali: false);

                var reportData = new Dictionary<string, object>
                {
                    { "SavingAcWiseBalanceDataset", rows },
                    { "Request", request },
                    { "HeaderDataSet", headerData },
                    { "Format", upperFormat },
                    { "IsNepali", false },
                    { "PageSetting", PageSetting }
                };

                var html = await _jsReportService.RenderRazorToHtmlAndCacheAsync(
                    reportKey: reportKey,
                    reportPath: ViewPath,
                    data: reportData, ct: ct);

                return await ReportExportHelper.CompleteAsync(
                    html, reportKey, upperFormat, ReportName, pdfView: request.VisualReport,
                    totalRecords: rows.Count,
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

        private static void NormalizeFilters(SavingAcWiseBalanceRequest r)
        {
            if (r.DepositId <= 0) r.DepositId = -1;
            if (r.CollectorId <= 0) r.CollectorId = -1;
            if (r.MemberGroupId <= 0) r.MemberGroupId = -1;
            if (r.CollectionCenterId <= 0) r.CollectionCenterId = -1;

            r.BranchSelected = r.BranchSelected?.Replace(" ", "");
            if (r.BranchSelected == "0") r.BranchSelected = "-1";
        }
    }
}