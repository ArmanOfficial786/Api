//using Microsoft.Data.SqlClient;
//using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
//using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
//using System.Data;
//using System.Globalization;

//namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
//{
//    public class CashReceiptPrintRepository : ICashReceiptPrint
//    {
//        private readonly string _connectionString;

//        public CashReceiptPrintRepository(IConfiguration configuration)
//        {
//            // use your existing connection factory/name here
//            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
//        }

//        // ---------------- BILL ----------------
//        public async Task<CashReceiptPrintData> GetBillAsync(CashReceiptPrintRequest request)
//        {
//            await using var con = new SqlConnection(_connectionString);
//            await con.OpenAsync();

//            var (billNumber, dateOn) = await ResolveBillAsync(con, request);
//            var isNepali = string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);

//            await using var cmd = new SqlCommand("dbo.sp_5_43_GetCashReceiptPrint", con)
//            {
//                CommandType = CommandType.StoredProcedure,
//                CommandTimeout = 120
//            };

//            SqlParameter Out(string name) => new(name, SqlDbType.NVarChar, -1)
//            { Direction = ParameterDirection.InputOutput, Value = "" };

//            var pMemberId = Out("@MemberId");
//            var pMemberName = Out("@MemberName");
//            var pBillNo = Out("@BillNo");
//            var pPaymentDate = Out("@PaymentDate");
//            var pReceivedBy = Out("@ReceivedBy");
//            var pBalance = Out("@Balance");

//            cmd.Parameters.AddRange(new[] { pMemberId, pMemberName, pBillNo, pPaymentDate, pReceivedBy, pBalance });
//            cmd.Parameters.Add(new SqlParameter("@BillNoOn", SqlDbType.NVarChar, -1) { Value = billNumber });
//            cmd.Parameters.Add(new SqlParameter("@DateOn", SqlDbType.NVarChar, -1) { Value = dateOn });
//            cmd.Parameters.Add(new SqlParameter("@ShowBalance", SqlDbType.NVarChar, -1) { Value = request.ShowBalance ? "1" : "0" });
//            cmd.Parameters.Add(new SqlParameter("@DetailNarration", SqlDbType.NVarChar, -1) { Value = request.DetailNarration ? "1" : "0" });

//            var result = new CashReceiptPrintData
//            {
//                Columns = new List<string> { "Particulars", "Amount" }
//            };

//            // the SP returns AccountNo, Particulars, Amount, Type, ID -> keep only Particulars + Amount
//            await using (var reader = await cmd.ExecuteReaderAsync())
//            {
//                var iPart = reader.GetOrdinal("Particulars");
//                var iAmt = reader.GetOrdinal("Amount");
//                while (await reader.ReadAsync())
//                {
//                    var particulars = reader.IsDBNull(iPart) ? "" : Convert.ToString(reader.GetValue(iPart)) ?? "";
//                    var amount = reader.IsDBNull(iAmt)
//                        ? ""
//                        : Convert.ToDecimal(reader.GetValue(iAmt)).ToString("0.00", CultureInfo.InvariantCulture);

//                    result.Rows.Add(new Dictionary<string, string>
//                    {
//                        ["Particulars"] = particulars,
//                        ["Amount"] = amount
//                    });
//                }
//            } // reader must be closed before output parameters are available

//            string S(SqlParameter p) => p.Value is DBNull || p.Value == null ? "" : p.Value.ToString()!;

//            result.MemberId = S(pMemberId);
//            result.MemberName = S(pMemberName);
//            result.BillNo = S(pBillNo);
//            result.PaymentDate = S(pPaymentDate);
//            result.ReceivedBy = S(pReceivedBy);

//            decimal.TryParse(S(pBalance), NumberStyles.Any, CultureInfo.InvariantCulture, out var balance);
//            result.Balance = balance;
//            result.AmountInWords = FormatAmountInWords(balance, isNepali);

//            return result;
//        }

//        // ---------------- DETAIL ----------------
//        public async Task<CashReceiptPrintData> GetDetailAsync(CashReceiptPrintRequest request)
//        {
//            await using var con = new SqlConnection(_connectionString);
//            await con.OpenAsync();

//            var (billNumber, _) = await ResolveBillAsync(con, request);

//            // the SP concatenates @BillNo into dynamic SQL, so only digits are allowed
//            if (billNumber.Length == 0 || !billNumber.All(char.IsDigit))
//                throw new ArgumentException("Invalid Bill No.");

//            await using var cmd = new SqlCommand("dbo.sp_5_43_GetCashReceiptDetail", con)
//            {
//                CommandType = CommandType.StoredProcedure,
//                CommandTimeout = 120
//            };
//            cmd.Parameters.Add(new SqlParameter("@BillNo", SqlDbType.NVarChar, -1) { Value = billNumber });
//            cmd.Parameters.Add(new SqlParameter("@FromDate", SqlDbType.NVarChar, 100) { Value = ToSqlDate(request.FromDate) });
//            cmd.Parameters.Add(new SqlParameter("@ToDate", SqlDbType.NVarChar, 100) { Value = ToSqlDate(request.ToDate) });

//            var result = new CashReceiptPrintData { BillNo = billNumber };

//            await using var reader = await cmd.ExecuteReaderAsync();
//            for (var i = 0; i < reader.FieldCount; i++) result.Columns.Add(reader.GetName(i));

//            while (await reader.ReadAsync())
//            {
//                var row = new Dictionary<string, string>();
//                for (var i = 0; i < reader.FieldCount; i++)
//                {
//                    var v = reader.GetValue(i);
//                    row[reader.GetName(i)] = v is DBNull ? ""
//                        : v is decimal d ? d.ToString("0.00", CultureInfo.InvariantCulture)
//                        : Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
//                }
//                result.Rows.Add(row);
//            }
//            return result;
//        }

//        // ---------------- helpers ----------------
//        // The SP needs the bill NUMBER (TransactionNumber) and a date on/before the bill date.
//        private static async Task<(string billNumber, string dateOn)> ResolveBillAsync(
//            SqlConnection con, CashReceiptPrintRequest request)
//        {
//            if (request.BillId > 0)
//            {
//                await using var cmd = new SqlCommand(
//                    "SELECT TOP 1 TransactionNumber, TransactionOn FROM AcoTransaction WHERE AcoTransactionId = @id", con);
//                cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.BigInt) { Value = request.BillId });
//                await using var r = await cmd.ExecuteReaderAsync();
//                if (await r.ReadAsync())
//                {
//                    var number = Convert.ToString(r.GetValue(0))?.Trim() ?? "";
//                    var on = Convert.ToDateTime(r.GetValue(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
//                    if (number.Length > 0) return (number, on);
//                }
//            }

//            var billNo = (request.BillNo ?? "").Trim();
//            return (billNo, ToSqlDate(request.FromDate));
//        }

//        // Must be an English (AD) date. If your UI sends BS dates, convert them before this point.
//        private static string ToSqlDate(string? text)
//        {
//            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
//                return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
//            throw new ArgumentException("Invalid date: " + text);
//        }

//        // ---------------- Amount in words ----------------
//        private static readonly string[] EnglishSmall =
//        {
//    "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten",
//    "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
//};

//        private static readonly string[] EnglishTens =
//        {
//    "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"
//};

//        // Nepali has a distinct word for every number from 0 to 99
//        private static readonly string[] NepaliSmall =
//        {
//    "शून्य", "एक", "दुई", "तीन", "चार", "पाँच", "छ", "सात", "आठ", "नौ",
//    "दश", "एघार", "बाह्र", "तेह्र", "चौध", "पन्ध्र", "सोह्र", "सत्र", "अठार", "उन्नाइस",
//    "बीस", "एक्काइस", "बाइस", "तेइस", "चौबीस", "पच्चीस", "छब्बीस", "सत्ताइस", "अठ्ठाइस", "उनन्तीस",
//    "तीस", "एकतीस", "बत्तीस", "तेत्तीस", "चौँतीस", "पैँतीस", "छत्तीस", "सैँतीस", "अठतीस", "उनचालीस",
//    "चालीस", "एकचालीस", "बयालीस", "त्रिचालीस", "चौवालीस", "पैंतालीस", "छयालीस", "सतचालीस", "अठचालीस", "उनन्चास",
//    "पचास", "एकाउन्न", "बाउन्न", "त्रिपन्न", "चवन्न", "पचपन्न", "छपन्न", "सन्ताउन्न", "अन्ठाउन्न", "उनान्साठी",
//    "साठी", "एकसट्ठी", "बैसट्ठी", "त्रिसट्ठी", "चौँसट्ठी", "पैँसट्ठी", "छयसट्ठी", "सतसट्ठी", "अठसट्ठी", "उनान्सत्तरी",
//    "सत्तरी", "एकहत्तर", "बहत्तर", "त्रिहत्तर", "चौहत्तर", "पचहत्तर", "छयहत्तर", "सतहत्तर", "अठहत्तर", "उनासी",
//    "अस्सी", "एकासी", "बयासी", "त्रियासी", "चौरासी", "पचासी", "छयासी", "सतासी", "अठासी", "उनान्नब्बे",
//    "नब्बे", "एकानब्बे", "बयानब्बे", "त्रियानब्बे", "चौरानब्बे", "पन्चानब्बे", "छयानब्बे", "सन्तानब्बे", "अन्ठानब्बे", "उनान्सय"
//};

//        public static string FormatAmountInWords(decimal amount, bool nepali)
//        {
//            amount = Math.Abs(amount);

//            var rupees = (long)Math.Truncate(amount);
//            var paisa = (int)Math.Round((amount - rupees) * 100m, MidpointRounding.AwayFromZero);
//            if (paisa == 100)
//            {
//                rupees++;
//                paisa = 0;
//            }

//            var rupeesInWords = rupees == 0
//                ? (nepali ? NepaliSmall[0] : EnglishSmall[0])
//                : NumberToWords(rupees, nepali);

//            if (nepali)
//            {
//                var nepaliText = $"अक्षरुपी: {rupeesInWords}";
//                if (paisa > 0) nepaliText += $" र {NumberToWords(paisa, true)} पैसा";
//                return nepaliText + " मात्र";
//            }

//            var englishText = $"NRs. {rupeesInWords}";
//            if (paisa > 0) englishText += $" and {NumberToWords(paisa, false)} Paisa";
//            return englishText + " Only";
//        }

//        // Nepali/Indian grouping: Arab (100 crore), Crore, Lakh, Thousand, Hundred
//        private static string NumberToWords(long n, bool nepali)
//        {
//            if (n <= 0) return nepali ? NepaliSmall[0] : EnglishSmall[0];

//            var parts = new List<string>();

//            void Group(long divisor, string en, string ne)
//            {
//                var count = n / divisor;
//                if (count > 0)
//                {
//                    parts.Add(NumberToWords(count, nepali) + " " + (nepali ? ne : en));
//                    n %= divisor;
//                }
//            }

//            Group(1_000_000_000L, "Arab", "अर्ब");
//            Group(10_000_000L, "Crore", "करोड");
//            Group(100_000L, "Lakh", "लाख");
//            Group(1_000L, "Thousand", "हजार");
//            Group(100L, "Hundred", "सय");

//            if (n > 0) parts.Add(Under100(n, nepali));

//            return string.Join(" ", parts);
//        }

//        private static string Under100(long n, bool nepali)
//        {
//            if (nepali) return NepaliSmall[n];
//            if (n < 20) return EnglishSmall[n];
//            var tens = EnglishTens[n / 10];
//            return n % 10 == 0 ? tens : tens + " " + EnglishSmall[n % 10];
//        }

//    }
//}




using Microsoft.Data.SqlClient;
using NexgenCosysReport.Dtos.RequestDtos.MemberAccount.SavingAcWiseReport;
using NexgenCosysReport.Inteface.ServiceInterface.MemberAccount.SavingAcWiseReport;
using System.Data;
using System.Globalization;

namespace NexgenCosysReport.Repository.MemberAccount.SavingAcWiseReport
{
    public class CashReceiptPrintRepository : ICashReceiptPrint
    {
        private readonly string _connectionString;

        public CashReceiptPrintRepository(IConfiguration configuration)
        {
            _connectionString = ResolveConnectionString(configuration);
        }

        private static string ResolveConnectionString(IConfiguration configuration)
        {
            var entries = configuration.GetSection("ConnectionStrings").GetChildren()
                .Where(c => !string.IsNullOrWhiteSpace(c.Value)).ToList();

            foreach (var name in new[] { "DefaultConnection", "Default", "DbConnection", "SqlConnection", "ConnectionString" })
            {
                var value = configuration.GetConnectionString(name);
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }

            var byDefault = entries.FirstOrDefault(c => c.Key.Contains("Default", StringComparison.OrdinalIgnoreCase));
            if (byDefault != null) return byDefault.Value!;
            if (entries.Count > 0) return entries[0].Value!;

            throw new InvalidOperationException("No connection string found under \"ConnectionStrings\" in appsettings.json.");
        }

        // ---------------- BILL ----------------
        public async Task<CashReceiptPrintData> GetBillAsync(CashReceiptPrintRequest request)
        {
            await using var con = new SqlConnection(_connectionString);
            await con.OpenAsync();

            var (billNumber, dateOn) = await ResolveBillAsync(con, request);
            var isNepali = string.Equals(request.Language, "Nepali", StringComparison.OrdinalIgnoreCase);
            var showBalance = request.ShowBalance ? "1" : "0";
            var narration = request.DetailNarration ? "1" : "0";

            await using var cmd = new SqlCommand("dbo.sp_5_43_GetCashReceiptPrint", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            SqlParameter Out(string name) => new(name, SqlDbType.NVarChar, -1)
            { Direction = ParameterDirection.InputOutput, Value = "" };

            var pMemberId = Out("@MemberId");
            var pMemberName = Out("@MemberName");
            var pBillNo = Out("@BillNo");
            var pPaymentDate = Out("@PaymentDate");
            var pReceivedBy = Out("@ReceivedBy");
            var pBalance = Out("@Balance");

            cmd.Parameters.AddRange(new[] { pMemberId, pMemberName, pBillNo, pPaymentDate, pReceivedBy, pBalance });
            cmd.Parameters.Add(new SqlParameter("@BillNoOn", SqlDbType.NVarChar, -1) { Value = billNumber });
            cmd.Parameters.Add(new SqlParameter("@DateOn", SqlDbType.NVarChar, -1) { Value = dateOn });
            cmd.Parameters.Add(new SqlParameter("@ShowBalance", SqlDbType.NVarChar, -1) { Value = showBalance });
            cmd.Parameters.Add(new SqlParameter("@DetailNarration", SqlDbType.NVarChar, -1) { Value = narration });

            var result = new CashReceiptPrintData
            {
                Columns = new List<string> { "Particulars", "Amount" }
            };

            try
            {
                // the SP returns AccountNo, Particulars, Amount, Type, ID -> keep only Particulars + Amount
                await using (var reader = await cmd.ExecuteReaderAsync())
                {
                    var iPart = reader.GetOrdinal("Particulars");
                    var iAmt = reader.GetOrdinal("Amount");
                    while (await reader.ReadAsync())
                    {
                        var particulars = reader.IsDBNull(iPart) ? "" : Convert.ToString(reader.GetValue(iPart)) ?? "";
                        var amount = reader.IsDBNull(iAmt)
                            ? ""
                            : Convert.ToDecimal(reader.GetValue(iAmt)).ToString("0.00", CultureInfo.InvariantCulture);

                        result.Rows.Add(new Dictionary<string, string>
                        {
                            ["Particulars"] = particulars,
                            ["Amount"] = amount
                        });
                    }
                } // reader must be closed before output parameters are available
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException(
                    $"{ex.Procedure ?? "sp_5_43_GetCashReceiptPrint"} line {ex.LineNumber}: {ex.Message} " +
                    $"[BillNoOn='{billNumber}', DateOn='{dateOn}', ShowBalance='{showBalance}']", ex);
            }

            string S(SqlParameter p) => p.Value is DBNull || p.Value == null ? "" : p.Value.ToString()!;

            result.MemberId = S(pMemberId);
            result.MemberName = S(pMemberName);
            result.BillNo = S(pBillNo);
            result.PaymentDate = S(pPaymentDate);
            result.ReceivedBy = S(pReceivedBy);

            decimal.TryParse(S(pBalance), NumberStyles.Any, CultureInfo.InvariantCulture, out var balance);
            result.Balance = balance;
            result.AmountInWords = FormatAmountInWords(balance, isNepali);

            return result;
        }

        // ---------------- DETAIL ----------------
        public async Task<CashReceiptPrintData> GetDetailAsync(CashReceiptPrintRequest request)
        {
            await using var con = new SqlConnection(_connectionString);
            await con.OpenAsync();

            var (billNumber, billDate) = await ResolveBillAsync(con, request);

            // the SP concatenates @BillNo into dynamic SQL, so only digits are allowed
            if (billNumber.Length == 0 || !billNumber.All(char.IsDigit))
                throw new ArgumentException("Invalid Bill No.");

            var (from, to) = await ResolveRangeAsync(con, request, billDate);

            await using var cmd = new SqlCommand("dbo.sp_5_43_GetCashReceiptDetail", con)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };
            cmd.Parameters.Add(new SqlParameter("@BillNo", SqlDbType.NVarChar, -1) { Value = billNumber });
            cmd.Parameters.Add(new SqlParameter("@FromDate", SqlDbType.NVarChar, 100) { Value = from });
            cmd.Parameters.Add(new SqlParameter("@ToDate", SqlDbType.NVarChar, 100) { Value = to });

            var result = new CashReceiptPrintData { BillNo = billNumber };

            try
            {
                await using var reader = await cmd.ExecuteReaderAsync();
                for (var i = 0; i < reader.FieldCount; i++) result.Columns.Add(reader.GetName(i));

                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, string>();
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        var v = reader.GetValue(i);
                        row[reader.GetName(i)] = v is DBNull ? ""
                            : v is decimal d ? d.ToString("0.00", CultureInfo.InvariantCulture)
                            : Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
                    }
                    result.Rows.Add(row);
                }
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException(
                    $"{ex.Procedure ?? "sp_5_43_GetCashReceiptDetail"} line {ex.LineNumber}: {ex.Message} " +
                    $"[BillNo='{billNumber}', From='{from}', To='{to}']", ex);
            }

            return result;
        }

        // ---------------- bill / date resolving ----------------

        // Dropdown text looks like "Google Playstore Account - MR-01-5794 - 1000001202".
        // The real bill number is the digits after the last " - ". BillId may hold the number or the transaction id.
        private static async Task<(string billNumber, string dateOn)> ResolveBillAsync(
            SqlConnection con, CashReceiptPrintRequest request)
        {
            var numberCandidates = new List<string>();

            void Add(string? value)
            {
                var n = NormalizeNumber(value);
                if (n.Length > 0 && n.All(char.IsDigit) && n.Length <= 18 && !numberCandidates.Contains(n))
                    numberCandidates.Add(n);
            }

            var text = (request.BillNo ?? "").Trim();
            if (text.Length > 0)
            {
                var last = text.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                               .LastOrDefault();
                Add(last);
                Add(text);
            }
            if (request.BillId > 0) Add(request.BillId.ToString(CultureInfo.InvariantCulture));

            var bs = NormalizeBs(request.FromDate);

            foreach (var candidate in numberCandidates)
            {
                // 1) candidate as TransactionNumber (prefer the row whose BS date matches the From Date)
                await using (var cmd = new SqlCommand(
                    @"SELECT TOP 1 TransactionNumber, TransactionOn
                      FROM AcoTransaction
                      WHERE IsActive = 1 AND TransactionNumber = @n
                      ORDER BY CASE WHEN REPLACE(CONVERT(nvarchar(30), TransactionOnBs), '/', '-') = @bs THEN 0 ELSE 1 END,
                               AcoTransactionId DESC", con))
                {
                    cmd.Parameters.Add(new SqlParameter("@n", SqlDbType.NVarChar, 50) { Value = candidate });
                    cmd.Parameters.Add(new SqlParameter("@bs", SqlDbType.NVarChar, 30) { Value = bs });
                    var found = await ReadBillRowAsync(cmd);
                    if (found != null) return found.Value;
                }

                // 2) candidate as AcoTransactionId (only for BillId)
                if (request.BillId > 0 && candidate == request.BillId.ToString(CultureInfo.InvariantCulture))
                {
                    await using var cmd = new SqlCommand(
                        "SELECT TOP 1 TransactionNumber, TransactionOn FROM AcoTransaction WHERE AcoTransactionId = @id", con);
                    cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.BigInt) { Value = request.BillId });
                    var found = await ReadBillRowAsync(cmd);
                    if (found != null) return found.Value;
                }
            }

            throw new ArgumentException("Bill No not found: " + (string.IsNullOrWhiteSpace(text) ? request.BillId.ToString() : text));
        }

        private static async Task<(string, string)?> ReadBillRowAsync(SqlCommand cmd)
        {
            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync() || r.IsDBNull(0) || r.IsDBNull(1)) return null;

            var number = NormalizeNumber(Convert.ToString(r.GetValue(0), CultureInfo.InvariantCulture));
            var on = Convert.ToDateTime(r.GetValue(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return number.Length == 0 ? null : (number, on);
        }

        // The UI sends BS dates (e.g. 2079-08-23). The detail SP filters on the English TransactionOn,
        // so find the English range through TransactionOnBs; fall back to the bill's own date.
        private static async Task<(string from, string to)> ResolveRangeAsync(
            SqlConnection con, CashReceiptPrintRequest request, string billDate)
        {
            var fromBs = NormalizeBs(request.FromDate);
            var toBs = NormalizeBs(request.ToDate);

            if (fromBs.Length > 0 && toBs.Length > 0)
            {
                await using var cmd = new SqlCommand(
                    @"SELECT MIN(TransactionOn), MAX(TransactionOn)
                      FROM AcoTransaction
                      WHERE IsActive = 1
                        AND REPLACE(CONVERT(nvarchar(30), TransactionOnBs), '/', '-') BETWEEN @f AND @t", con);
                cmd.Parameters.Add(new SqlParameter("@f", SqlDbType.NVarChar, 30) { Value = fromBs });
                cmd.Parameters.Add(new SqlParameter("@t", SqlDbType.NVarChar, 30) { Value = toBs });

                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync() && !r.IsDBNull(0) && !r.IsDBNull(1))
                {
                    var min = Convert.ToDateTime(r.GetValue(0));
                    var max = Convert.ToDateTime(r.GetValue(1));
                    var bill = DateTime.Parse(billDate, CultureInfo.InvariantCulture);
                    if (bill < min) min = bill;
                    if (bill > max) max = bill;
                    return (min.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                            max.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                }
            }

            return (billDate, billDate);
        }

        // "2389.00" -> "2389", " 2389 " -> "2389"
        private static string NormalizeNumber(string? text)
        {
            var t = (text ?? "").Trim();
            if (t.Contains('.')) t = t.TrimEnd('0').TrimEnd('.');
            return t;
        }

        // "2079/8/3" or "2079-08-03" -> "2079-08-03"; anything else -> ""
        private static string NormalizeBs(string? text)
        {
            var parts = (text ?? "").Trim().Split(new[] { '-', '/', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3
                && int.TryParse(parts[0], out var y)
                && int.TryParse(parts[1], out var m)
                && int.TryParse(parts[2], out var d))
                return $"{y:0000}-{m:00}-{d:00}";
            return "";
        }

        // ---------------- Amount in words ----------------
        private static readonly string[] EnglishSmall =
        {
            "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten",
            "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
        };

        private static readonly string[] EnglishTens =
        {
            "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"
        };

        private static readonly string[] NepaliSmall =
        {
            "शून्य", "एक", "दुई", "तीन", "चार", "पाँच", "छ", "सात", "आठ", "नौ",
            "दश", "एघार", "बाह्र", "तेह्र", "चौध", "पन्ध्र", "सोह्र", "सत्र", "अठार", "उन्नाइस",
            "बीस", "एक्काइस", "बाइस", "तेइस", "चौबीस", "पच्चीस", "छब्बीस", "सत्ताइस", "अठ्ठाइस", "उनन्तीस",
            "तीस", "एकतीस", "बत्तीस", "तेत्तीस", "चौँतीस", "पैँतीस", "छत्तीस", "सैँतीस", "अठतीस", "उनचालीस",
            "चालीस", "एकचालीस", "बयालीस", "त्रिचालीस", "चौवालीस", "पैंतालीस", "छयालीस", "सतचालीस", "अठचालीस", "उनन्चास",
            "पचास", "एकाउन्न", "बाउन्न", "त्रिपन्न", "चवन्न", "पचपन्न", "छपन्न", "सन्ताउन्न", "अन्ठाउन्न", "उनान्साठी",
            "साठी", "एकसट्ठी", "बैसट्ठी", "त्रिसट्ठी", "चौँसट्ठी", "पैँसट्ठी", "छयसट्ठी", "सतसट्ठी", "अठसट्ठी", "उनान्सत्तरी",
            "सत्तरी", "एकहत्तर", "बहत्तर", "त्रिहत्तर", "चौहत्तर", "पचहत्तर", "छयहत्तर", "सतहत्तर", "अठहत्तर", "उनासी",
            "अस्सी", "एकासी", "बयासी", "त्रियासी", "चौरासी", "पचासी", "छयासी", "सतासी", "अठासी", "उनान्नब्बे",
            "नब्बे", "एकानब्बे", "बयानब्बे", "त्रियानब्बे", "चौरानब्बे", "पन्चानब्बे", "छयानब्बे", "सन्तानब्बे", "अन्ठानब्बे", "उनान्सय"
        };

        public static string FormatAmountInWords(decimal amount, bool nepali)
        {
            amount = Math.Abs(amount);

            var rupees = (long)Math.Truncate(amount);
            var paisa = (int)Math.Round((amount - rupees) * 100m, MidpointRounding.AwayFromZero);
            if (paisa == 100)
            {
                rupees++;
                paisa = 0;
            }

            var rupeesInWords = rupees == 0
                ? (nepali ? NepaliSmall[0] : EnglishSmall[0])
                : NumberToWords(rupees, nepali);

            if (nepali)
            {
                var nepaliText = $"अक्षरुपी: {rupeesInWords}";
                if (paisa > 0) nepaliText += $" र {NumberToWords(paisa, true)} पैसा";
                return nepaliText + " मात्र";
            }

            var englishText = $"NRs. {rupeesInWords}";
            if (paisa > 0) englishText += $" and {NumberToWords(paisa, false)} Paisa";
            return englishText + " Only";
        }

        private static string NumberToWords(long n, bool nepali)
        {
            if (n <= 0) return nepali ? NepaliSmall[0] : EnglishSmall[0];

            var parts = new List<string>();

            void Group(long divisor, string en, string ne)
            {
                var count = n / divisor;
                if (count > 0)
                {
                    parts.Add(NumberToWords(count, nepali) + " " + (nepali ? ne : en));
                    n %= divisor;
                }
            }

            Group(1_000_000_000L, "Arab", "अर्ब");
            Group(10_000_000L, "Crore", "करोड");
            Group(100_000L, "Lakh", "लाख");
            Group(1_000L, "Thousand", "हजार");
            Group(100L, "Hundred", "सय");

            if (n > 0) parts.Add(Under100(n, nepali));

            return string.Join(" ", parts);
        }

        private static string Under100(long n, bool nepali)
        {
            if (nepali) return NepaliSmall[n];
            if (n < 20) return EnglishSmall[n];
            var tens = EnglishTens[n / 10];
            return n % 10 == 0 ? tens : tens + " " + EnglishSmall[n % 10];
        }
    }
}