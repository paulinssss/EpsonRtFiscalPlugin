using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    internal static class EpsonXmlResponseParser
    {
        public static EpsonResponse Parse(string rawXml)
        {
            if (string.IsNullOrWhiteSpace(rawXml))
            {
                return new EpsonResponse
                {
                    Success = false,
                    Code = "FP_NO_ANSWER",
                    RawXml = rawXml ?? string.Empty
                };
            }

            XDocument doc;
            try
            {
                doc = XDocument.Parse(rawXml);
            }
            catch (Exception ex)
            {
                throw new EpsonProtocolException(
                    "INVALID_XML",
                    $"Invalid XML response from Epson RT printer: {ex.Message}",
                    rawResponseXml: rawXml,
                    innerException: ex);
            }

            var responseElement = doc.Descendants().FirstOrDefault(e =>
                string.Equals(e.Name.LocalName, "response", StringComparison.OrdinalIgnoreCase));

            if (responseElement == null)
            {
                throw new EpsonProtocolException(
                    "INVALID_RESPONSE",
                    "Missing <response> element in Epson RT SOAP reply.",
                    rawResponseXml: rawXml);
            }

            var successAttr = responseElement.Attribute("success")?.Value;
            var success = string.Equals(successAttr, "true", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(successAttr, "1", StringComparison.OrdinalIgnoreCase);

            var response = new EpsonResponse
            {
                Success = success,
                Code = responseElement.Attribute("code")?.Value ?? string.Empty,
                Status = responseElement.Attribute("status")?.Value ?? string.Empty,
                RawXml = rawXml
            };

            var addInfoElement = responseElement.Elements().FirstOrDefault(e =>
                string.Equals(e.Name.LocalName, "addInfo", StringComparison.OrdinalIgnoreCase));

            if (addInfoElement != null)
            {
                string rawDate = null;
                string rawTime = null;

                foreach (var child in addInfoElement.Elements())
                {
                    var name = child.Name.LocalName;
                    var value = child.Value?.Trim() ?? string.Empty;
                    response.AddInfo.RawFields[name] = value;

                    if (string.Equals(name, "fiscalReceiptNumber", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.FiscalReceiptNumber = ParseNullableInt(value);
                    else if (string.Equals(name, "zRepNumber", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.ZRepNumber = ParseNullableInt(value);
                    else if (string.Equals(name, "fiscalReceiptAmount", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.FiscalReceiptAmount = ParseNullableDecimal(value);
                    else if (string.Equals(name, "receiptISODateTime", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.ReceiptIsoDateTime = value;
                    else if (string.Equals(name, "fiscalReceiptDate", StringComparison.OrdinalIgnoreCase))
                        rawDate = value;
                    else if (string.Equals(name, "fiscalReceiptTime", StringComparison.OrdinalIgnoreCase))
                        rawTime = value;
                    else if (string.Equals(name, "serialNumber", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.SerialNumber = value;
                    else if (string.Equals(name, "printerStatus", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(name, "fpStatus", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.PrinterStatus = value;
                    else if (string.Equals(name, "responseCommand", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.ResponseCommand = value;
                    else if (string.Equals(name, "responseData", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.ResponseData = value;
                    else if (string.Equals(name, "rtType", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtType = value;
                    else if (string.Equals(name, "rtMainStatus", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtMainStatus = value;
                    else if (string.Equals(name, "rtSubStatus", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtSubStatus = value;
                    else if (string.Equals(name, "rtDailyOpen", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtDailyOpen = ParseNullableBoolFlag(value);
                    else if (string.Equals(name, "rtNoWorkingPeriod", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtNoWorkingPeriod = ParseNullableBoolFlag(value);
                    else if (string.Equals(name, "rtTrainingMode", StringComparison.OrdinalIgnoreCase))
                        response.AddInfo.RtTrainingMode = value;
                }

                if (string.IsNullOrWhiteSpace(response.AddInfo.ReceiptIsoDateTime) && !string.IsNullOrWhiteSpace(rawDate))
                {
                    response.AddInfo.ReceiptIsoDateTime = CombineLegacyDateTime(rawDate, rawTime);
                }
            }

            return response;
        }

        private static string CombineLegacyDateTime(string dateStr, string timeStr)
        {
            var formats = new[] { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy" };
            var combined = string.IsNullOrWhiteSpace(timeStr) ? dateStr.Trim() : $"{dateStr.Trim()} {timeStr.Trim()}";
            if (DateTime.TryParseExact(combined, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                return dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            }

            return combined;
        }

        private static bool? ParseNullableBoolFlag(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();
            if (trimmed == "1" || string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (trimmed == "0" || string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase))
                return false;

            return null;
        }

        private static int? ParseNullableInt(string value)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
            return null;
        }

        private static decimal? ParseNullableDecimal(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var normalized = value.Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
            return null;
        }
    }
}
