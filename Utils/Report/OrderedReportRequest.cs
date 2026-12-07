using System.Text.Json.Serialization;

namespace NexgenCosysReport.Utils.Report
{
    public abstract class OrderedReportRequest
    {
        public string? OrderBy { get; set; }

        // part of the rendered-report cache key
        [JsonIgnore]
        public string OrderKey => string.IsNullOrWhiteSpace(OrderBy) ? "none" : OrderBy.Replace(" ", "");

        internal OrderedReportRequest CloneWithoutOrder()
        {
            var copy = (OrderedReportRequest)MemberwiseClone();
            copy.OrderBy = null;
            return copy;
        }
    }

    public static class OrderedReportRequestExtensions
    {
        // same request without the sort order: used for the DATA cache key
        public static T WithoutOrder<T>(this T request) where T : OrderedReportRequest
            => (T)request.CloneWithoutOrder();
    }
}
