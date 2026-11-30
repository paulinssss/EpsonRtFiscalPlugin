using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    /// <summary>
    /// Builds SOAP/XML payloads compliant with Epson RT LAN (ePOS-Print XML / fpmate.cgi).
    /// </summary>
    internal static class EpsonXmlBuilder
    {
        private static readonly XNamespace SoapNs = "http://schemas.xmlsoap.org/soap/envelope/";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private const int MaxItemDescriptionLength = 38;
        private const int MaxMessageLength = 46;
        private const int DisplayLineLength = 20;

        public static string WrapSoapEnvelope(XElement bodyContent)
        {
            if (bodyContent == null)
                throw new ArgumentNullException(nameof(bodyContent));

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(SoapNs + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "s", SoapNs.NamespaceName),
                    new XElement(SoapNs + "Body", bodyContent)));

            return doc.Declaration + Environment.NewLine + doc.Root.ToString(SaveOptions.None);
        }

        public static string BuildFiscalReceipt(EpsonFiscalReceiptRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var op = FormatOperator(request.Operator);
            var root = new XElement("printerFiscalReceipt");

            if (!string.IsNullOrWhiteSpace(request.DisplayHeaderLine1) || !string.IsNullOrWhiteSpace(request.DisplayHeaderLine2))
            {
                root.Add(new XElement("displayText",
                    new XAttribute("operator", op),
                    new XAttribute("data", FormatDisplayData(request.DisplayHeaderLine1, request.DisplayHeaderLine2))));
            }

            var headerIndex = 1;
            foreach (var msg in request.HeaderMessages.Where(m => !string.IsNullOrWhiteSpace(m)))
            {
                root.Add(new XElement("printRecMessage",
                    new XAttribute("operator", op),
                    new XAttribute("messageType", "1"),
                    new XAttribute("index", headerIndex.ToString(Invariant)),
                    new XAttribute("font", "1"),
                    new XAttribute("message", SanitizeText(msg, MaxMessageLength))));
                headerIndex++;
            }

            // Smart E-Receipt (Scontrinosmart) paperless commands: 1-133 (Digital Only, Next Doc) + 1-132 (Customer Type/ID)
            if (request.EmissionMode == ReceiptEmissionMode.DigitalSmartOnly
                || request.EmissionMode == ReceiptEmissionMode.DigitalSmartWithQrSlip)
            {
                var op2 = Math.Max(1, Math.Min(12, request.Operator)).ToString("00", Invariant);
                root.Add(new XElement("directIO",
                    new XAttribute("command", "1133"),
                    new XAttribute("data", op2 + "0102")));

                string data1132;
                if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
                {
                    var email = SanitizeText(request.CustomerEmail.Trim(), 256).PadRight(256, ' ');
                    data1132 = op2 + "01" + email;
                }
                else
                {
                    data1132 = op2 + "03" + new string(' ', 256);
                }

                root.Add(new XElement("directIO",
                    new XAttribute("command", "1132"),
                    new XAttribute("data", data1132)));
            }

            root.Add(new XElement("beginFiscalReceipt", new XAttribute("operator", op)));

            if (!string.IsNullOrWhiteSpace(request.LotteryCode))
            {
                root.Add(new XElement("printRecLotteryID",
                    new XAttribute("operator", op),
                    new XAttribute("code", request.LotteryCode.Trim().ToUpperInvariant())));
            }

            foreach (var item in request.Items)
            {
                root.Add(new XElement("printRecItem",
                    new XAttribute("operator", op),
                    new XAttribute("description", SanitizeText(item.Description, MaxItemDescriptionLength)),
                    new XAttribute("quantity", FormatQuantity(item.Quantity)),
                    new XAttribute("unitPrice", FormatAmount(item.UnitPrice)),
                    new XAttribute("department", item.Department.ToString(Invariant)),
                    new XAttribute("justification", item.Justification.ToString(Invariant))));

                if (item.ItemDiscountAmount > 0m)
                {
                    root.Add(new XElement("printRecItemAdjustment",
                        new XAttribute("operator", op),
                        new XAttribute("description", SanitizeText(
                            string.IsNullOrWhiteSpace(item.ItemDiscountDescription) ? "Sconto" : item.ItemDiscountDescription,
                            MaxItemDescriptionLength)),
                        new XAttribute("adjustmentType", "0"),
                        new XAttribute("amount", FormatAmount(item.ItemDiscountAmount)),
                        new XAttribute("department", item.Department.ToString(Invariant)),
                        new XAttribute("justification", "2")));
                }

                if (item.ItemSurchargeAmount > 0m)
                {
                    root.Add(new XElement("printRecItemAdjustment",
                        new XAttribute("operator", op),
                        new XAttribute("description", SanitizeText(
                            string.IsNullOrWhiteSpace(item.ItemSurchargeDescription) ? "Maggiorazione" : item.ItemSurchargeDescription,
                            MaxItemDescriptionLength)),
                        new XAttribute("adjustmentType", "2"),
                        new XAttribute("amount", FormatAmount(item.ItemSurchargeAmount)),
                        new XAttribute("department", item.Department.ToString(Invariant)),
                        new XAttribute("justification", "2")));
                }
            }

            foreach (var adj in request.SubtotalAdjustments.Where(a => a.Amount > 0m))
            {
                root.Add(new XElement("printRecSubtotalAdjustment",
                    new XAttribute("operator", op),
                    new XAttribute("description", SanitizeText(adj.Description, MaxItemDescriptionLength)),
                    new XAttribute("adjustmentType", adj.AdjustmentType.ToString(Invariant)),
                    new XAttribute("amount", FormatAmount(adj.Amount)),
                    new XAttribute("justification", "2")));
            }

            var footerIndex = 1;
            foreach (var msg in request.FooterMessages.Where(m => !string.IsNullOrWhiteSpace(m)))
            {
                root.Add(new XElement("printRecMessage",
                    new XAttribute("operator", op),
                    new XAttribute("messageType", "3"),
                    new XAttribute("index", footerIndex.ToString(Invariant)),
                    new XAttribute("font", "1"),
                    new XAttribute("message", SanitizeText(msg, MaxMessageLength))));
                footerIndex++;
            }

            if (request.OpenDrawer)
            {
                root.Add(new XElement("openDrawer", new XAttribute("operator", op)));
            }

            AppendPayments(root, op, request.Payments);

            root.Add(new XElement("endFiscalReceipt", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        /// <summary>
        /// Builds an Epson RT Commercial Void (Documento Commerciale emesso per Annullamento)
        /// compliant with ePOS Fiscal Print Solution Guide Rev U (Sections 5.6.2, 11.29, 11.30).
        /// </summary>
        public static string BuildFiscalVoid(
            EpsonFiscalRefundRequest request,
            bool useNdcMode = false,
            bool includeManualFallbackLines = false)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (request.Reference == null)
                throw new ArgumentNullException(nameof(request.Reference));

            var op = FormatOperator(request.Operator);
            var refData = request.Reference;
            var zRep = FormatFourDigits(refData.ZRepNumber);
            var docNum = FormatFourDigits(refData.FiscalReceiptNumber);
            var dateStr = refData.FiscalReceiptDate.ToString("ddMMyyyy", Invariant);
            var serial = FormatSerialNumber(refData.SerialNumber);

            var voidMessage = $"VOID {zRep} {docNum} {dateStr} {serial}";
            var itemTag = useNdcMode ? "printRecRefund" : "printRecItem";

            var root = new XElement("printerFiscalReceipt",
                new XElement("printRecMessage",
                    new XAttribute("operator", op),
                    new XAttribute("message", voidMessage),
                    new XAttribute("messageType", "4")));

            // Include manual void lines only when requested (e.g. ND/POS/VR or fallback on INCOMPLETE FILE)
            if (includeManualFallbackLines && request.Items.Count > 0)
            {
                root.Add(new XElement("beginFiscalReceipt", new XAttribute("operator", op)));

                foreach (var item in request.Items)
                {
                    root.Add(new XElement(itemTag,
                        new XAttribute("operator", op),
                        new XAttribute("description", SanitizeText(item.Description, MaxItemDescriptionLength)),
                        new XAttribute("quantity", FormatQuantity(item.Quantity)),
                        new XAttribute("unitPrice", FormatAmount(item.UnitPrice)),
                        new XAttribute("department", item.Department.ToString(Invariant)),
                        new XAttribute("justification", item.Justification.ToString(Invariant))));
                }

                if (request.OpenDrawer)
                {
                    root.Add(new XElement("openDrawer", new XAttribute("operator", op)));
                }

                AppendPayments(root, op, request.Payments);
                root.Add(new XElement("endFiscalReceipt", new XAttribute("operator", op)));
            }

            return WrapSoapEnvelope(root);
        }

        /// <summary>
        /// Builds an Epson RT Partial Refund (Documento Commerciale di Reso Merce)
        /// compliant with ePOS Fiscal Print Solution Guide Rev U (Sections 5.5, 11.28).
        /// Uses printRecRefund when SET 14/58 = 1/SI (Ndc mode), or printRecItem when SET 14/58 = 0/NO.
        /// </summary>
        public static string BuildFiscalRefund(EpsonFiscalRefundRequest request, bool useNdcMode = true)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (request.Reference == null)
                throw new ArgumentNullException(nameof(request.Reference));

            var op = FormatOperator(request.Operator);
            var refData = request.Reference;
            var zRep = FormatFourDigits(refData.ZRepNumber);
            var docNum = FormatFourDigits(refData.FiscalReceiptNumber);
            var dateStr = refData.FiscalReceiptDate.ToString("ddMMyyyy", Invariant);
            var serial = FormatSerialNumber(refData.SerialNumber);

            var refundMessage = $"REFUND {zRep} {docNum} {dateStr} {serial}";
            var itemTag = useNdcMode ? "printRecRefund" : "printRecItem";

            var root = new XElement("printerFiscalReceipt");
            root.Add(new XElement("printRecMessage",
                new XAttribute("operator", op),
                new XAttribute("message", refundMessage),
                new XAttribute("messageType", "4")));
            root.Add(new XElement("beginFiscalReceipt", new XAttribute("operator", op)));

            foreach (var item in request.Items)
            {
                root.Add(new XElement(itemTag,
                    new XAttribute("operator", op),
                    new XAttribute("description", SanitizeText(item.Description, MaxItemDescriptionLength)),
                    new XAttribute("quantity", FormatQuantity(item.Quantity)),
                    new XAttribute("unitPrice", FormatAmount(item.UnitPrice)),
                    new XAttribute("department", item.Department.ToString(Invariant)),
                    new XAttribute("justification", item.Justification.ToString(Invariant))));
            }

            if (request.OpenDrawer)
            {
                root.Add(new XElement("openDrawer", new XAttribute("operator", op)));
            }

            AppendPayments(root, op, request.Payments);

            root.Add(new XElement("endFiscalReceipt", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildNonFiscalDocument(int operatorCode, IEnumerable<EpsonNonFiscalLine> lines)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerNonFiscal",
                new XElement("beginNonFiscal", new XAttribute("operator", op)));

            if (lines != null)
            {
                foreach (var line in lines)
                {
                    var font = Math.Max(1, Math.Min(4, line.Font));
                    var text = SanitizeNonFiscalLine(line.Text);
                    root.Add(new XElement("printNormal",
                        new XAttribute("operator", op),
                        new XAttribute("font", font.ToString(Invariant)),
                        new XAttribute("data", text)));
                }
            }

            root.Add(new XElement("endNonFiscal", new XAttribute("operator", op)));
            return WrapSoapEnvelope(root);
        }

        /// <summary>
        /// Builds a compact non-fiscal QR slip (Phase 2 of Smart E-Receipt) compliant with Epson Rev U:
        /// uses printNormal (data attribute) and printBarCode with codeType="QRCODE2".
        /// </summary>
        public static string BuildQrSlipNonFiscalDocument(
            int operatorCode,
            EpsonQrSlipRequest slip,
            string subtitleLine,
            string orderLine,
            string totalLine,
            string scanPromptLine,
            string nonFiscalDisclaimerLine)
        {
            if (slip == null)
                throw new ArgumentNullException(nameof(slip));

            var op = FormatOperator(operatorCode);
            var width = Math.Max(32, Math.Min(64, slip.LineWidth > 0 ? slip.LineWidth : 48));
            var sep = new string('-', width);

            var root = new XElement("printerNonFiscal",
                new XElement("beginNonFiscal", new XAttribute("operator", op)));

            void AddLine(int font, string text)
            {
                root.Add(new XElement("printNormal",
                    new XAttribute("operator", op),
                    new XAttribute("font", font.ToString(Invariant)),
                    new XAttribute("data", SanitizeNonFiscalLine(text ?? string.Empty))));
            }

            string Center(string text, int lineCols)
            {
                var clean = SanitizeText(text ?? string.Empty, lineCols);
                var pad = Math.Max(0, (lineCols - clean.Length) / 2);
                return new string(' ', pad) + clean;
            }

            AddLine(1, sep);
            if (!string.IsNullOrWhiteSpace(slip.HeaderTitle))
                AddLine(2, Center(slip.HeaderTitle, width));
            if (!string.IsNullOrWhiteSpace(orderLine))
                AddLine(4, Center(orderLine, width));

            if (!string.IsNullOrWhiteSpace(slip.TableInfo) || !string.IsNullOrWhiteSpace(slip.OperatorName))
            {
                var left = SanitizeText(slip.TableInfo ?? string.Empty, width / 2);
                var right = SanitizeText(slip.OperatorName ?? string.Empty, width / 2);
                var spaces = Math.Max(1, width - left.Length - right.Length);
                AddLine(1, left + new string(' ', spaces) + right);
            }

            AddLine(1, sep);

            if (!string.IsNullOrWhiteSpace(subtitleLine))
                AddLine(1, subtitleLine);

            var fiscalRef = $"RT: {FormatSerialNumber(slip.SerialNumber)}  Z: {FormatFourDigits(slip.ZRepNumber)}  Doc: {FormatFourDigits(slip.FiscalReceiptNumber)}";
            AddLine(1, fiscalRef);

            if (!string.IsNullOrWhiteSpace(slip.ReceiptDateTimeDisplay))
                AddLine(1, slip.ReceiptDateTimeDisplay);

            if (!string.IsNullOrWhiteSpace(totalLine))
                AddLine(2, totalLine);

            AddLine(1, sep);

            if (!string.IsNullOrWhiteSpace(slip.QrCodeUrl))
            {
                if (!string.IsNullOrWhiteSpace(scanPromptLine))
                    AddLine(1, Center(scanPromptLine, width));

                var qrSize = Math.Max(2, Math.Min(8, slip.QrCodeSize));
                var safeUrl = slip.QrCodeUrl.Trim();
                if (safeUrl.Length > 256)
                    safeUrl = safeUrl.Substring(0, 256);

                // Official Epson Rev U syntax (pages 41-42): QRCODE2 without 1D attributes
                root.Add(new XElement("printBarCode",
                    new XAttribute("operator", op),
                    new XAttribute("qRCodeAlignment", "1"),
                    new XAttribute("qRCodeSize", qrSize.ToString(Invariant)),
                    new XAttribute("qRCodeErrorCorrection", "1"),
                    new XAttribute("codeType", "QRCODE2"),
                    new XAttribute("code", safeUrl)));

                AddLine(1, string.Empty);
            }

            if (!string.IsNullOrWhiteSpace(nonFiscalDisclaimerLine))
                AddLine(1, Center(nonFiscalDisclaimerLine, width));

            AddLine(1, sep);
            root.Add(new XElement("endNonFiscal", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        /// <summary>
        /// Builds H1=9; H2=226 (READ SPECIFIC E-RECEIPT STATUS) directIO command (24 chars data).
        /// </summary>
        public static string BuildReadEReceiptStatusDirectIo(int zRepNumber, int docNumber, DateTime receiptDate, string tillId = "00000000")
        {
            var till = (string.IsNullOrWhiteSpace(tillId) ? "00000000" : tillId.Trim()).PadLeft(8, '0');
            if (till.Length > 8)
                till = till.Substring(0, 8);

            var data = till
                       + FormatFourDigits(zRepNumber)
                       + FormatFourDigits(docNumber)
                       + receiptDate.ToString("ddMMyy", Invariant)
                       + "00";

            return BuildDirectIo("9226", data);
        }

        public static string BuildXReport(int operatorCode, string displayLine1 = null, string displayLine2 = null)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerFiscalReport");

            if (!string.IsNullOrWhiteSpace(displayLine1) || !string.IsNullOrWhiteSpace(displayLine2))
            {
                root.Add(new XElement("displayText",
                    new XAttribute("operator", op),
                    new XAttribute("data", FormatDisplayData(displayLine1, displayLine2))));
            }

            root.Add(new XElement("printXReport", new XAttribute("operator", op)));
            return WrapSoapEnvelope(root);
        }

        public static string BuildZReport(int operatorCode, int zTimeoutMs = 30000, string displayLine1 = null, string displayLine2 = null)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerFiscalReport");

            if (!string.IsNullOrWhiteSpace(displayLine1) || !string.IsNullOrWhiteSpace(displayLine2))
            {
                root.Add(new XElement("displayText",
                    new XAttribute("operator", op),
                    new XAttribute("data", FormatDisplayData(displayLine1, displayLine2))));
            }

            root.Add(new XElement("printZReport",
                new XAttribute("operator", op),
                new XAttribute("timeout", Math.Max(10000, zTimeoutMs).ToString(Invariant))));

            return WrapSoapEnvelope(root);
        }

        public static string BuildDisplayText(int operatorCode, string line1, string line2)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerCommand",
                new XElement("displayText",
                    new XAttribute("operator", op),
                    new XAttribute("data", FormatDisplayData(line1, line2))));

            return WrapSoapEnvelope(root);
        }

        public static string BuildClearDisplay(int operatorCode)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerCommand",
                new XElement("clearText", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildOpenDrawer(int operatorCode)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerCommand",
                new XElement("openDrawer", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildResetPrinter(int operatorCode)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerCommand",
                new XElement("resetPrinter", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildQueryPrinterStatus(int operatorCode, int statusType = 0)
        {
            var op = FormatOperator(operatorCode);
            var typeStr = statusType == 1 ? "1" : "0";
            var root = new XElement("printerCommand",
                new XElement("queryPrinterStatus",
                    new XAttribute("operator", op),
                    new XAttribute("statusType", typeStr)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildGetSerialNumber(int operatorCode)
        {
            var op = FormatOperator(operatorCode);
            var root = new XElement("printerCommand",
                new XElement("getSerialNumber", new XAttribute("operator", op)));

            return WrapSoapEnvelope(root);
        }

        public static string BuildDirectIo(string command, string data = "")
        {
            var root = new XElement("printerCommand",
                new XElement("directIO",
                    new XAttribute("command", command ?? string.Empty),
                    new XAttribute("data", data ?? string.Empty)));

            return WrapSoapEnvelope(root);
        }

        public static string FormatDisplayData(string line1, string line2)
        {
            var l1 = SanitizeText(line1 ?? string.Empty, DisplayLineLength).PadRight(DisplayLineLength);
            var l2 = SanitizeText(line2 ?? string.Empty, DisplayLineLength).PadRight(DisplayLineLength);
            return l1 + l2;
        }

        private static void AppendPayments(XElement root, string op, IList<EpsonPaymentItem> payments)
        {
            if (payments == null || payments.Count == 0)
            {
                root.Add(new XElement("printRecTotal",
                    new XAttribute("operator", op),
                    new XAttribute("description", "CONTANTI"),
                    new XAttribute("payment", "0.00"),
                    new XAttribute("paymentType", "0"),
                    new XAttribute("index", "0"),
                    new XAttribute("justification", "2")));
                return;
            }

            foreach (var p in payments)
            {
                var paymentAmount = p.SettleFullBalance ? 0m : Math.Max(0m, p.Amount);
                root.Add(new XElement("printRecTotal",
                    new XAttribute("operator", op),
                    new XAttribute("description", SanitizeText(
                        string.IsNullOrWhiteSpace(p.Description) ? "PAGAMENTO" : p.Description,
                        MaxItemDescriptionLength)),
                    new XAttribute("payment", FormatAmount(paymentAmount)),
                    new XAttribute("paymentType", p.PaymentType.ToString(Invariant)),
                    new XAttribute("index", p.Index.ToString(Invariant)),
                    new XAttribute("justification", "2")));
            }
        }

        private static string FormatOperator(int operatorCode)
        {
            var clamped = Math.Max(1, Math.Min(99, operatorCode));
            return clamped.ToString(Invariant);
        }

        private static string FormatAmount(decimal value)
        {
            return decimal.Round(Math.Abs(value), 2, MidpointRounding.AwayFromZero).ToString("0.00", Invariant);
        }

        private static string FormatQuantity(decimal value)
        {
            var abs = Math.Abs(value);
            if (abs < 0.001m)
                abs = 1m;
            return decimal.Round(abs, 3, MidpointRounding.AwayFromZero).ToString("0.000", Invariant);
        }

        private static string FormatFourDigits(int value)
        {
            var clamped = Math.Max(0, Math.Min(9999, value));
            return clamped.ToString("0000", Invariant);
        }

        private static string FormatSerialNumber(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
                return "ND";

            var clean = SanitizeText(serialNumber.Trim().ToUpperInvariant(), 11);
            return string.IsNullOrEmpty(clean) ? "ND" : clean;
        }

        private static string SanitizeText(string input, int maxLength)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            var sb = new StringBuilder(Math.Min(input.Length, maxLength));
            foreach (var ch in input)
            {
                if (ch == '\r' || ch == '\n' || ch == '\t')
                {
                    sb.Append(' ');
                }
                else if (ch >= 32 && ch <= 126)
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append(MapAccentToAscii(ch));
                }

                if (sb.Length >= maxLength)
                    break;
            }

            return sb.ToString().TrimEnd();
        }

        private static string SanitizeNonFiscalLine(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            var sb = new StringBuilder(input.Length);
            foreach (var ch in input)
            {
                if (ch == '\r' || ch == '\n')
                    continue;
                if (ch >= 32 && ch <= 126)
                    sb.Append(ch);
                else
                    sb.Append(MapAccentToAscii(ch));
            }

            return sb.ToString();
        }

        private static char MapAccentToAscii(char ch)
        {
            switch (ch)
            {
                case 'à': case 'á': case 'â': case 'ä': return 'a';
                case 'À': case 'Á': case 'Â': case 'Ä': return 'A';
                case 'è': case 'é': case 'ê': case 'ë': return 'e';
                case 'È': case 'É': case 'Ê': case 'Ë': return 'E';
                case 'ì': case 'í': case 'î': case 'ï': return 'i';
                case 'Ì': case 'Í': case 'Î': case 'Ï': return 'I';
                case 'ò': case 'ó': case 'ô': case 'ö': return 'o';
                case 'Ò': case 'Ó': case 'Ô': case 'Ö': return 'O';
                case 'ù': case 'ú': case 'û': case 'ü': return 'u';
                case 'Ù': case 'Ú': case 'Û': case 'Ü': return 'U';
                case '€': return 'E';
                default: return ' ';
            }
        }
    }
}
