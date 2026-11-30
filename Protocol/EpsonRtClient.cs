using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Resto.Front.Api.EpsonRtFiscalPlugin.Configuration;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    /// <summary>
    /// Thread-safe HTTP/SOAP client for Epson RT fiscal printers (/cgi-bin/fpmate.cgi).
    /// </summary>
    internal sealed class EpsonRtClient : IEpsonRtClient
    {
        private readonly SemaphoreSlim transportLock = new SemaphoreSlim(1, 1);
        private readonly object clientSync = new object();

        private EpsonDeviceSettings settings;
        private HttpClient httpClient;
        private bool disposed;

        public EpsonRtClient(EpsonDeviceSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            RebuildHttpClient();
        }

        public void Configure(EpsonDeviceSettings newSettings)
        {
            settings = newSettings ?? throw new ArgumentNullException(nameof(newSettings));
            RebuildHttpClient();
            PluginContext.Log.Info($"EpsonRtClient configured for {GetEndpointUrl(settings.TimeoutMs)}.");
        }

        public EpsonResponse ConnectAndQueryStatus()
        {
            PluginContext.Log.Info($"EpsonRtClient connecting to {GetEndpointUrl(settings.TimeoutMs)}...");
            return QueryPrinterStatus();
        }

        public void Disconnect()
        {
            PluginContext.Log.Info("EpsonRtClient disconnected.");
        }

        public EpsonResponse PrintFiscalReceipt(EpsonFiscalReceiptRequest request)
        {
            var xml = EpsonXmlBuilder.BuildFiscalReceipt(request);
            try
            {
                return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: settings.AutoResetOnDirtyState);
            }
            catch (EpsonProtocolException ex) when (IsSmartReceiptUnsupportedError(request, ex))
            {
                PluginContext.Log.Warn(
                    $"EpsonRtClient: Smart E-Receipt (1132/1133) rejected with [{ex.ErrorCode}] status={ex.PrinterStatus}. " +
                    "Resetting printer and falling back transparently to PaperStandard...");

                try
                {
                    ResetPrinter();
                }
                catch (Exception resetEx)
                {
                    PluginContext.Log.Warn($"EpsonRtClient: resetPrinter during E-Receipt fallback failed: {resetEx.Message}");
                }

                request.EmissionMode = ReceiptEmissionMode.PaperStandard;
                var fallbackXml = EpsonXmlBuilder.BuildFiscalReceipt(request);
                var fallbackResponse = SendSoap(fallbackXml, settings.TimeoutMs, allowAutoResetRetry: false);
                fallbackResponse.FallbackToPaperApplied = true;
                return fallbackResponse;
            }
        }

        public EpsonResponse PrintFiscalVoid(EpsonFiscalRefundRequest request)
        {
            var hasSpecificSerial = HasSpecificRtSerialNumber(request?.Reference?.SerialNumber);
            var xml = EpsonXmlBuilder.BuildFiscalVoid(
                request,
                useNdcMode: false,
                includeManualFallbackLines: !hasSpecificSerial);

            try
            {
                return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
            }
            catch (EpsonProtocolException ex) when (hasSpecificSerial && IsIncompleteFileError(ex))
            {
                PluginContext.Log.Warn(
                    "EpsonRtClient: automatic VOID returned INCOMPLETE FILE (document not found on EJ or SET 14/68=SI). Retrying with manual void lines...");
                var manualXml = EpsonXmlBuilder.BuildFiscalVoid(
                    request,
                    useNdcMode: false,
                    includeManualFallbackLines: true);
                return SendSoap(manualXml, settings.TimeoutMs, allowAutoResetRetry: false);
            }
        }

        public EpsonResponse PrintFiscalRefund(EpsonFiscalRefundRequest request)
        {
            var xml = EpsonXmlBuilder.BuildFiscalRefund(request, useNdcMode: settings.UseNdcRefundMode);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        private static bool HasSpecificRtSerialNumber(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
                return false;

            var s = serialNumber.Trim().ToUpperInvariant();
            return s != "ND" && s != "POS" && s != "VR";
        }

        private static bool IsIncompleteFileError(EpsonProtocolException ex)
        {
            return ex != null
                   && ex.ErrorCode != null
                   && ex.ErrorCode.IndexOf("INCOMPLETE FILE", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public EpsonResponse PrintNonFiscalDocument(IEnumerable<EpsonNonFiscalLine> lines)
        {
            var xml = EpsonXmlBuilder.BuildNonFiscalDocument(settings.DefaultOperator, lines);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public EpsonResponse PrintQrSlip(
            EpsonQrSlipRequest slip,
            string subtitleLine,
            string orderLine,
            string totalLine,
            string scanPromptLine,
            string nonFiscalDisclaimerLine)
        {
            var xml = EpsonXmlBuilder.BuildQrSlipNonFiscalDocument(
                settings.DefaultOperator,
                slip,
                subtitleLine,
                orderLine,
                totalLine,
                scanPromptLine,
                nonFiscalDisclaimerLine);

            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public EpsonEReceiptStatusResult TryQueryEReceiptStatus(int zRepNumber, int docNumber, DateTime receiptDate)
        {
            const int maxAttempts = 3;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var xml = EpsonXmlBuilder.BuildReadEReceiptStatusDirectIo(zRepNumber, docNumber, receiptDate);
                    var response = SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
                    var parsed = ParseEReceipt9226Response(response?.AddInfo?.ResponseData);
                    if (parsed != null && parsed.IsReady)
                        return parsed;

                    // RESULT="01" means still in TO SEND queue; wait briefly and retry
                    if (parsed != null && parsed.Result == "01" && attempt < maxAttempts)
                    {
                        Thread.Sleep(600);
                        continue;
                    }

                    return parsed;
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"EpsonRtClient: directIO 9226 (attempt {attempt}) failed: {ex.Message}");
                    return null;
                }
            }

            return null;
        }

        /// <summary>
        /// Parses responseData of H1=9; H2=226 (READ SPECIFIC E-RECEIPT STATUS, Communication Protocol v8.1 pp. 298-299).
        /// Layout: TILL(8) + Z(4) + REC(4) + DATE(6) + RESULT(2) + RES_CODE(5) + CUST_TYPE(2) + CUST_ID(128) + UUID(40) + URL(255).
        /// </summary>
        internal static EpsonEReceiptStatusResult ParseEReceipt9226Response(string responseData)
        {
            if (string.IsNullOrEmpty(responseData) || responseData.Length < 31)
                return null;

            var result = responseData.Substring(22, 2).Trim();
            var resultCode = responseData.Substring(24, 5).Trim();
            var custType = responseData.Substring(29, 2).Trim();

            var uuid = responseData.Length >= 199
                ? responseData.Substring(159, 40).Trim()
                : string.Empty;

            var url = responseData.Length > 199
                ? responseData.Substring(199, Math.Min(255, responseData.Length - 199)).Trim()
                : string.Empty;

            var fullUrl = url;
            if (!string.IsNullOrWhiteSpace(url)
                && !string.IsNullOrWhiteSpace(uuid)
                && (custType == "03" || custType == "05")
                && url.IndexOf(uuid, StringComparison.OrdinalIgnoreCase) < 0)
            {
                fullUrl = url.EndsWith("/", StringComparison.Ordinal) || url.EndsWith("=", StringComparison.Ordinal)
                    ? url + uuid
                    : url + "/" + uuid;
            }

            return new EpsonEReceiptStatusResult
            {
                Result = result,
                ResultCode = resultCode,
                CustomerType = custType,
                Uuid = uuid,
                Url = url,
                FullDownloadUrl = fullUrl
            };
        }

        private static bool IsSmartReceiptUnsupportedError(EpsonFiscalReceiptRequest request, EpsonProtocolException ex)
        {
            if (request == null || ex == null)
                return false;

            if (request.EmissionMode == ReceiptEmissionMode.PaperStandard)
                return false;

            if (!string.Equals(ex.ErrorCode, "PRINTER ERROR", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(ex.PrinterStatus, "18", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var raw = ex.RawResponseXml ?? string.Empty;
            return raw.IndexOf("<lastCommand>132</lastCommand>", StringComparison.OrdinalIgnoreCase) >= 0
                   || raw.IndexOf("<lastCommand>133</lastCommand>", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public EpsonResponse PrintXReport(string displayLine1 = null, string displayLine2 = null)
        {
            var xml = EpsonXmlBuilder.BuildXReport(settings.DefaultOperator, displayLine1, displayLine2);
            return SendSoap(xml, Math.Max(settings.TimeoutMs, 20000), allowAutoResetRetry: false);
        }

        public EpsonResponse PrintZReport(string displayLine1 = null, string displayLine2 = null)
        {
            var zTimeout = Math.Max(settings.TimeoutMs, 30000);
            var xml = EpsonXmlBuilder.BuildZReport(settings.DefaultOperator, zTimeout, displayLine1, displayLine2);
            return SendSoap(xml, zTimeout + 5000, allowAutoResetRetry: false);
        }

        public EpsonResponse OpenDrawer()
        {
            var xml = EpsonXmlBuilder.BuildOpenDrawer(settings.DefaultOperator);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public EpsonResponse ResetPrinter()
        {
            var xml = EpsonXmlBuilder.BuildResetPrinter(settings.DefaultOperator);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public EpsonResponse QueryPrinterStatus()
        {
            var xml = EpsonXmlBuilder.BuildQueryPrinterStatus(settings.DefaultOperator, statusType: 0);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public EpsonResponse QueryRtStatus()
        {
            var xml = EpsonXmlBuilder.BuildQueryPrinterStatus(settings.DefaultOperator, statusType: 1);
            return SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
        }

        public string TryGetSerialNumber(string rtTypeHint = null)
        {
            // 1. Try high-level <getSerialNumber /> (supported from fpmate.cgi >= 1.043)
            try
            {
                var xml = EpsonXmlBuilder.BuildGetSerialNumber(settings.DefaultOperator);
                var response = SendSoap(xml, settings.TimeoutMs, allowAutoResetRetry: false);
                if (!string.IsNullOrWhiteSpace(response?.AddInfo?.SerialNumber))
                    return response.AddInfo.SerialNumber.Trim().ToUpperInvariant();
            }
            catch (Exception ex)
            {
                PluginContext.Log.Info($"EpsonRtClient: getSerialNumber not available (requires fpmate >= 1.043), falling back to directIO 3217: {ex.Message}");
            }

            // 2. Fallback to native PDU command 3-217 (GET FISCAL SERIAL NUMBER)
            try
            {
                var opData = Math.Max(1, Math.Min(12, settings.DefaultOperator)).ToString("00");
                var directIoXml = EpsonXmlBuilder.BuildDirectIo("3217", opData);
                var response = SendSoap(directIoXml, settings.TimeoutMs, allowAutoResetRetry: false);
                var assembled = ParseSerialFrom3217Response(response?.AddInfo?.ResponseData, rtTypeHint);
                if (!string.IsNullOrWhiteSpace(assembled))
                {
                    PluginContext.Log.Info($"EpsonRtClient: resolved RT serial number '{assembled}' via directIO 3217 (raw='{response?.AddInfo?.ResponseData}').");
                    return assembled;
                }
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"EpsonRtClient: directIO 3217 serial lookup failed: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Parses the 12-byte responseData of H1=3; H2=217: OP(2) + SN(6) + MOD(2) + VENDOR(2)
        /// and combines it with rtType (from 1-138) into the 11-char RT serial (VENDOR + rtType + MOD + SN).
        /// </summary>
        internal static string ParseSerialFrom3217Response(string responseData, string rtTypeHint = null)
        {
            if (string.IsNullOrWhiteSpace(responseData))
                return null;

            var clean = responseData.Trim().ToUpperInvariant();
            if (clean.Length < 12)
                return null;

            // Layout: [0..1]=OP, [2..7]=SN (6 digits), [8..9]=MOD (EX/EY/EB/EC/EA), [10..11]=VENDOR (99)
            var sn = clean.Substring(2, 6);
            var mod = clean.Substring(8, 2);
            var vendor = clean.Substring(10, 2);

            var rtType = !string.IsNullOrWhiteSpace(rtTypeHint)
                ? rtTypeHint.Trim().Substring(0, 1).ToUpperInvariant()
                : InferRtTypeFromModel(mod);

            return vendor + rtType + mod + sn;
        }

        private static string InferRtTypeFromModel(string mod)
        {
            switch (mod)
            {
                case "EX": // FP-81 II RT MOD
                case "EY": // FP-90 III RT MOD
                    return "M";
                case "EA": // RT Server
                    return "S";
                default:   // EB / EC native RT
                    return "I";
            }
        }

        public void TryDisplayText(string line1, string line2)
        {
            if (disposed)
                return;

            var xml = EpsonXmlBuilder.BuildDisplayText(settings.DefaultOperator, line1, line2);
            TrySendBestEffort(xml);
        }

        public void TryClearDisplay()
        {
            if (disposed)
                return;

            var xml = EpsonXmlBuilder.BuildClearDisplay(settings.DefaultOperator);
            TrySendBestEffort(xml);
        }

        private void TrySendBestEffort(string soapXml)
        {
            if (!transportLock.Wait(200))
                return;

            try
            {
                var response = SendSoapCore(soapXml, Math.Min(settings.TimeoutMs, 4000));
                if (!response.Success)
                {
                    PluginContext.Log.Warn($"EpsonRtClient display command returned non-success: code='{response.Code}', status='{response.Status}'.");
                }
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"EpsonRtClient best-effort display command failed: {ex.Message}");
            }
            finally
            {
                transportLock.Release();
            }
        }

        private EpsonResponse SendSoap(string soapXml, int timeoutMs, bool allowAutoResetRetry)
        {
            transportLock.Wait();
            try
            {
                var response = SendSoapCore(soapXml, timeoutMs);
                if (response.Success)
                    return response;

                if (allowAutoResetRetry && string.Equals(response.Code, "PRINTER ERROR", StringComparison.OrdinalIgnoreCase))
                {
                    PluginContext.Log.Warn("EpsonRtClient: PRINTER ERROR received with AutoResetOnDirtyState enabled. Sending resetPrinter and retrying once...");
                    var resetXml = EpsonXmlBuilder.BuildResetPrinter(settings.DefaultOperator);
                    SendSoapCore(resetXml, settings.TimeoutMs);
                    response = SendSoapCore(soapXml, timeoutMs);
                    if (response.Success)
                        return response;
                }

                throw new EpsonProtocolException(
                    response.Code,
                    MapErrorMessage(response.Code, response.Status),
                    response.Status,
                    response.RawXml);
            }
            finally
            {
                transportLock.Release();
            }
        }

        private EpsonResponse SendSoapCore(string soapXml, int timeoutMs)
        {
            var url = GetEndpointUrl(timeoutMs);

            if (settings.LogXmlTraffic)
            {
                PluginContext.Log.Info($"EpsonRtClient TX [{url}]:{Environment.NewLine}{soapXml}");
            }

            HttpClient client;
            lock (clientSync)
            {
                client = httpClient;
            }

            using (var cts = new CancellationTokenSource(timeoutMs + 2000))
            using (var requestMessage = new HttpRequestMessage(HttpMethod.Post, url))
            {
                requestMessage.Headers.Add("SOAPAction", "\"\"");
                requestMessage.Content = new StringContent(soapXml, Encoding.UTF8, "text/xml");
                requestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("text/xml")
                {
                    CharSet = "utf-8"
                };

                try
                {
                    var httpResponse = client.SendAsync(requestMessage, cts.Token).GetAwaiter().GetResult();
                    var responseBody = httpResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                    if (settings.LogXmlTraffic)
                    {
                        PluginContext.Log.Info($"EpsonRtClient RX [{(int)httpResponse.StatusCode}]:{Environment.NewLine}{responseBody}");
                    }

                    if (!httpResponse.IsSuccessStatusCode)
                    {
                        throw new EpsonProtocolException(
                            "HTTP_" + (int)httpResponse.StatusCode,
                            string.Format(Strings.ErrorHttpFormat, (int)httpResponse.StatusCode, httpResponse.ReasonPhrase),
                            rawResponseXml: responseBody);
                    }

                    return EpsonXmlResponseParser.Parse(responseBody);
                }
                catch (EpsonProtocolException)
                {
                    throw;
                }
                catch (TaskCanceledException ex)
                {
                    throw new EpsonProtocolException(
                        "FP_NO_ANSWER",
                        MapErrorMessage("FP_NO_ANSWER", null),
                        innerException: ex);
                }
                catch (HttpRequestException ex)
                {
                    throw new EpsonProtocolException(
                        "FP_NO_ANSWER",
                        MapErrorMessage("FP_NO_ANSWER", null),
                        innerException: ex);
                }
            }
        }

        private string GetEndpointUrl(int timeoutMs)
        {
            var scheme = settings.UseHttps ? "https" : "http";
            var host = string.IsNullOrWhiteSpace(settings.Host) ? "127.0.0.1" : settings.Host.Trim();
            var port = settings.Port > 0 ? settings.Port : (settings.UseHttps ? 443 : 80);
            var safeTimeout = Math.Max(1000, timeoutMs);
            return $"{scheme}://{host}:{port}/cgi-bin/fpmate.cgi?timeout={safeTimeout}&reply_decimal_separator=.";
        }

        private void RebuildHttpClient()
        {
            lock (clientSync)
            {
                var old = httpClient;
                var handler = new HttpClientHandler
                {
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
                };

                if (settings.UseHttps && settings.IgnoreSslErrors)
                {
                    handler.ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true;
                }

                httpClient = new HttpClient(handler)
                {
                    Timeout = Timeout.InfiniteTimeSpan
                };

                old?.Dispose();
            }
        }

        public static string MapErrorMessage(string code, string status)
        {
            var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
            switch (normalized)
            {
                case "EPTR_REC_EMPTY":
                    return Strings.ErrorPaperEmpty;
                case "EPTR_COVER_OPEN":
                    return Strings.ErrorCoverOpen;
                case "PRINTER ERROR":
                    return string.Format(Strings.ErrorPrinterErrorFormat, status ?? string.Empty);
                case "FP_NO_ANSWER":
                    return Strings.ErrorNoAnswer;
                default:
                    return string.Format(Strings.ErrorGenericFormat, string.IsNullOrEmpty(code) ? "UNKNOWN" : code, status ?? string.Empty);
            }
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            lock (clientSync)
            {
                httpClient?.Dispose();
                httpClient = null;
            }
            transportLock.Dispose();
        }
    }
}
