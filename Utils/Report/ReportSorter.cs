using System.Linq.Expressions;
using System.Reflection;

namespace NexgenCosysReport.Utils.Report
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SortKeyAttribute : Attribute
    {
        public string? Name { get; init; }      // key the frontend sends; defaults to the property name
        public bool Desc { get; init; }         // sort descending
        public bool DashPrefix { get; init; }   // webform: substring(X,1,len-charindex('-',X)-1), then X
    }

    public static class ReportSorter
    {
        private sealed record Rule<T>(Func<T, object?> Key, bool Desc, bool DashPrefix);

        // reflection runs once per DTO type, then is cached
        private static class Cache<T>
        {
            public static readonly Dictionary<string, Rule<T>> Rules = Build();

            private static Dictionary<string, Rule<T>> Build()
            {
                var rules = new Dictionary<string, Rule<T>>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in typeof(T).GetProperties())
                {
                    var attr = p.GetCustomAttribute<SortKeyAttribute>();
                    if (attr == null) continue;

                    var x = Expression.Parameter(typeof(T), "x");
                    var getter = Expression.Lambda<Func<T, object?>>(
                        Expression.Convert(Expression.Property(x, p), typeof(object)), x).Compile();

                    rules[(attr.Name ?? p.Name).Replace(" ", "")] = new Rule<T>(getter, attr.Desc, attr.DashPrefix);
                }
                return rules;
            }
        }

        private static readonly IComparer<string> TextComparer = Comparer<string>.Create(SqlText.Compare);

        // Never modifies the cached list. Empty or unknown order returns it unchanged
        // (stored procedure order, like the webform's "-- Select --").
        public static List<T> Sort<T>(List<T> rows, string? orderBy)
        {
            if (string.IsNullOrWhiteSpace(orderBy) ||
                !Cache<T>.Rules.TryGetValue(orderBy.Replace(" ", ""), out var rule))
                return rows;

            if (rule.DashPrefix)
                return rows
                    .OrderBy(r => SqlText.DashPrefix(rule.Key(r) as string), TextComparer)
                    .ThenBy(r => (rule.Key(r) as string) ?? "", TextComparer)
                    .ToList();

            return (rule.Desc
                    ? rows.OrderByDescending(rule.Key, SqlText.ObjectComparer)
                    : rows.OrderBy(rule.Key, SqlText.ObjectComparer))
                .ToList();   // stable: ties keep the stored procedure order
        }
    }

    // mimics how SQL Server sorts the webform's order by expressions
    public static class SqlText
    {
        // case-insensitive; punctuation ('_', '-', ' ') sorts before letters and digits;
        // independent of server culture settings
        public static int Compare(string? x, string? y)
        {
            x ??= ""; y ??= "";
            var n = Math.Min(x.Length, y.Length);
            for (var i = 0; i < n; i++)
            {
                var a = x[i]; var b = y[i];
                if (a == b) continue;
                var ra = char.IsLetterOrDigit(a) ? 1 : 0;
                var rb = char.IsLetterOrDigit(b) ? 1 : 0;
                if (ra != rb) return ra - rb;
                var ua = char.ToUpperInvariant(a); var ub = char.ToUpperInvariant(b);
                if (ua != ub) return ua.CompareTo(ub);
            }
            return x.Length.CompareTo(y.Length);
        }

        public static readonly IComparer<object?> ObjectComparer = Comparer<object?>.Create((a, b) =>
            a is string sa && b is string sb
                ? Compare(sa, sb)
                : Comparer<object>.Default.Compare(a!, b!));

        // SQL: substring(X, 1, (len(X) - charindex('-', X)) - 1)
        public static string DashPrefix(string? s)
        {
            s ??= "";
            var length = s.Length - (s.IndexOf('-') + 1) - 1;
            return length <= 0 ? "" : s.Substring(0, Math.Min(length, s.Length));
        }
    }
}
