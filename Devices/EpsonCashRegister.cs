using System;
using System.Collections.Generic;
using Resto.Front.Api.Attributes.JetBrains;
using Resto.Front.Api.Data.Device;
using Resto.Front.Api.Data.Device.Results;
using Resto.Front.Api.Data.Device.Settings;
using Resto.Front.Api.Data.Device.Tasks;
using Resto.Front.Api.Data.Security;
using Resto.Front.Api.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Configuration;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Mapping;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;
using Resto.Front.Api.EpsonRtFiscalPlugin.Services;
using Resto.Front.Api.EpsonRtFiscalPlugin.Storage;
using Resto.Front.Api.Exceptions;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Devices
{
    internal sealed class EpsonCashRegister : ICashRegister
    {
        public const string CommandResetPrinter = "ResetPrinter";
        public const string CommandPrintZReport = "PrintZReport";
        public const string CommandPrintXReport = "PrintXReport";
        public const string CommandQueryStatus = "QueryStatus";

        private readonly Guid deviceId;
        private readonly ActiveRegisterRegistry registerRegistry;
        private readonly LotteryCodeStore lotteryStore;
        private readonly ReceiptEmissionOverrideStore emissionOverrideStore;
        private readonly FiscalReceiptStore receiptStore;
        private readonly RefundReferenceResolver refundResolver;
        private readonly IEpsonRtClient client;

        [NotNull]
        private CashRegisterSettings cashRegisterSettings;
        private EpsonDeviceSettings typedSettings;
        private EpsonTaskMapper taskMapper;
        private State state = State.Stopped;

        private string lastSerialNumber = string.Empty;
        private int? lastZRepNumber;
        private int? lastFiscalReceiptNumber;
        private string lastRtcDateTime = string.Empty;
        private bool isInInactivePeriod;

        public EpsonCashRegister(
            Guid deviceId,
            [NotNull] CashRegisterSettings cashRegisterSettings,
            ActiveRegisterRegistry registerRegistry,
            LotteryCodeStore lotteryStore,
            ReceiptEmissionOverrideStore emissionOverrideStore)
        {
            this.deviceId = deviceId;
            this.cashRegisterSettings = cashRegisterSettings ?? throw new ArgumentNullException(nameof(cashRegisterSettings));
            this.registerRegistry = registerRegistry ?? throw new ArgumentNullException(nameof(registerRegistry));
            this.lotteryStore = lotteryStore ?? throw new ArgumentNullException(nameof(lotteryStore));
            this.emissionOverrideStore = emissionOverrideStore ?? throw new ArgumentNullException(nameof(emissionOverrideStore));

            typedSettings = new EpsonDeviceSettings(this.cashRegisterSettings);
            taskMapper = new EpsonTaskMapper(this.cashRegisterSettings, typedSettings);
            receiptStore = new FiscalReceiptStore(deviceId);
            lastSerialNumber = !string.IsNullOrWhiteSpace(typedSettings.FiscalSerialNumber)
                ? typedSettings.FiscalSerialNumber
                : (receiptStore.GetLastKnownSerialNumber() ?? string.Empty);
            refundResolver = new RefundReferenceResolver(receiptStore, ResolveEffectiveSerialNumber);
            client = new EpsonRtClient(typedSettings);
        }

        public Guid DeviceId => deviceId;

        public string DeviceName => Strings.DeviceFriendlyName;

        internal bool IsRunning => state == State.Running;

        internal bool IsLiveOrderDisplayEnabled => state == State.Running && typedSettings.EnableLiveOrderDisplay;

        internal ReceiptEmissionMode DefaultEmissionMode => typedSettings.ReceiptEmissionMode;

        public DeviceInfo GetDeviceInfo()
        {
            string comment;
            switch (state)
            {
                case State.Running:
                    if (isInInactivePeriod)
                    {
                        comment = Strings.StatusInactivePeriod;
                    }
                    else
                    {
                        comment = string.IsNullOrEmpty(lastSerialNumber)
                            ? Strings.StatusRunning
                            : $"{Strings.StatusRunning} ({lastSerialNumber})";
                    }
                    break;
                case State.Stopped:
                    comment = Strings.StatusStopped;
                    break;
                default:
                    comment = Strings.StatusFaulted;
                    break;
            }

            return new DeviceInfo
            {
                State = state,
                Comment = comment,
                Settings = cashRegisterSettings
            };
        }

        public void Start()
        {
            PluginContext.Log.Info($"Starting device '{DeviceName}' ({deviceId})...");
            try
            {
                var response = client.ConnectAndQueryStatus();
                UpdateCachedMetadata(response);

                state = State.Running;
                registerRegistry.Register(this);

                var rtType = CheckInactivePeriodAtStartup();

                var detectedSerial = client.TryGetSerialNumber(rtType);
                if (!string.IsNullOrWhiteSpace(detectedSerial))
                {
                    lastSerialNumber = detectedSerial.Trim().ToUpperInvariant();
                }
                else if (!string.IsNullOrWhiteSpace(typedSettings.FiscalSerialNumber))
                {
                    lastSerialNumber = typedSettings.FiscalSerialNumber;
                }

                PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}) started (Serial='{lastSerialNumber}', InactivePeriod={isInInactivePeriod}).");
            }
            catch (EpsonProtocolException ex)
            {
                state = State.Stopped;
                PluginContext.Log.Warn($"Device '{DeviceName}' ({deviceId}) start failed: [{ex.ErrorCode}] {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        public void Stop()
        {
            PluginContext.Log.Info($"Stopping device '{DeviceName}' ({deviceId})...");
            client.Disconnect();
            state = State.Stopped;
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}) stopped.");
        }

        public void Setup([NotNull] DeviceSettings newSettings)
        {
            if (newSettings == null)
                throw new ArgumentNullException(nameof(newSettings));

            cashRegisterSettings = (CashRegisterSettings)newSettings;
            typedSettings = new EpsonDeviceSettings(cashRegisterSettings);
            taskMapper = new EpsonTaskMapper(cashRegisterSettings, typedSettings);
            client.Configure(typedSettings);

            if (!string.IsNullOrWhiteSpace(typedSettings.FiscalSerialNumber))
                lastSerialNumber = typedSettings.FiscalSerialNumber;

            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}) settings updated (Serial='{lastSerialNumber}').");
        }

        public void RemoveDevice()
        {
            Stop();
            registerRegistry.Unregister(deviceId);
            client.Dispose();
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}) removed.");
        }

#if SYRVE_API_V9
        public CashRegisterResult DoCheque(
            ChequeTask chequeTask,
            IViewManager viewManager,
            IOperationDataContext operationDataContext,
            IOperationService operationService)
        {
            return ExecuteCheque(chequeTask, viewManager);
        }
#else
        public CashRegisterResult DoCheque(
            ChequeTask chequeTask,
            IViewManager viewManager,
            IOperationDataContext operationDataContext)
        {
            return ExecuteCheque(chequeTask, viewManager);
        }
#endif

        private CashRegisterResult ExecuteCheque(ChequeTask chequeTask, IViewManager viewManager)
        {
            EnsureStarted();

            if (chequeTask == null)
                throw new ArgumentNullException(nameof(chequeTask));

            try
            {
                CheckAndHandleInactivePeriodBeforeReceipt(viewManager);

                EpsonResponse response;

                if (chequeTask.IsRefund || chequeTask.IsCancellation)
                {
                    var refundRef = refundResolver.Resolve(chequeTask, viewManager);
                    var refundRequest = taskMapper.MapFiscalRefund(chequeTask, refundRef);

                    if (refundRef.Mode == FiscalRefundMode.FullVoid)
                    {
                        viewManager?.ChangeProgressBarMessage(Strings.ProgressPrintingVoid);
                        PluginContext.Log.Info(
                            $"Executing Full Void (Annullo) for Order #{chequeTask.OrderNumber} -> Z={refundRef.ZRepNumber:0000}, Doc={refundRef.FiscalReceiptNumber:0000}.");
                        response = client.PrintFiscalVoid(refundRequest);
                    }
                    else
                    {
                        viewManager?.ChangeProgressBarMessage(Strings.ProgressPrintingRefund);
                        PluginContext.Log.Info(
                            $"Executing Partial Refund (Reso) for Order #{chequeTask.OrderNumber} -> Z={refundRef.ZRepNumber:0000}, Doc={refundRef.FiscalReceiptNumber:0000}.");
                        response = client.PrintFiscalRefund(refundRequest);
                    }
                }
                else
                {
                    var effectiveMode = emissionOverrideStore.Take(chequeTask.OrderId) ?? typedSettings.ReceiptEmissionMode;
                    viewManager?.ChangeProgressBarMessage(
                        effectiveMode == ReceiptEmissionMode.PaperStandard
                            ? Strings.ProgressPrintingReceipt
                            : Strings.ProgressPrintingSmartReceipt);

                    var lotteryCode = lotteryStore.Get(chequeTask.OrderId);
                    var receiptRequest = taskMapper.MapFiscalReceipt(chequeTask, lotteryCode);
                    receiptRequest.EmissionMode = effectiveMode;

                    PluginContext.Log.Info(
                        $"Executing Fiscal Receipt for Order #{chequeTask.OrderNumber} (Mode={effectiveMode}, Items={receiptRequest.Items.Count}, Lottery='{receiptRequest.LotteryCode ?? "-"}').");

                    // Phase 1: Fiscal emission (DGFE)
                    response = client.PrintFiscalReceipt(receiptRequest);

                    if (response.FallbackToPaperApplied)
                    {
                        effectiveMode = ReceiptEmissionMode.PaperStandard;
                        PluginContext.Operations.AddErrorMessage(
                            Strings.SmartReceiptFallbackToPaperWarning,
                            Strings.DeviceFriendlyName,
                            TimeSpan.FromSeconds(15));
                    }

                    // Clear lottery code once printed and persist fiscal quadruple immediately (Phase 1 is final!)
                    lotteryStore.Take(chequeTask.OrderId);
                    UpdateCachedMetadata(response);

                    string qrCodeUrl = null;
                    if (effectiveMode == ReceiptEmissionMode.DigitalSmartWithQrSlip)
                    {
                        qrCodeUrl = ExecuteSmartQrSlipPhase2(chequeTask, response, viewManager);
                    }

                    PersistReceiptMetadata(chequeTask, response, effectiveMode, qrCodeUrl);
                }

                UpdateCachedMetadata(response);

                var result = BuildCashRegisterResult(response);
                result.ChequeVatTotalizers = taskMapper.BuildVatTotalizers(chequeTask);
                return result;
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"DoCheque failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        public CashRegisterResult DoBillCheque(BillTask billTask, IViewManager viewManager)
        {
            EnsureStarted();
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): DoBillCheque requested.");
            return GetCashRegisterData();
        }

        public CashRegisterResult DoOpenSession(OpenSessionTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): DoOpenSession requested by '{cashier?.Name}'.");
            return GetCashRegisterData();
        }

        public CashRegisterResult DoXReport(XReportTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            viewManager?.ChangeProgressBarMessage(Strings.ProgressPrintingXReport);
            return ExecuteManualXReport();
        }

        public CashRegisterResult DoZReport(ICafeSession cafeSession, ZReportTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            viewManager?.ChangeProgressBarMessage(Strings.ProgressPrintingZReport);
            return ExecuteManualZReport();
        }

        internal CashRegisterResult ExecuteManualXReport()
        {
            EnsureStarted();
            try
            {
                var response = client.PrintXReport(Strings.DisplayXReportLine1, Strings.DisplayXReportLine2);
                UpdateCachedMetadata(response);
                return BuildCashRegisterResult(response);
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"X-Report failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        internal CashRegisterResult ExecuteManualZReport()
        {
            EnsureStarted();
            try
            {
                var response = client.PrintZReport(Strings.DisplayZReportLine1, Strings.DisplayZReportLine2);
                isInInactivePeriod = false;
                UpdateCachedMetadata(response);
                return BuildCashRegisterResult(response);
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"Z-Report failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        internal void ExecuteResetPrinter()
        {
            EnsureStarted();
            try
            {
                var response = client.ResetPrinter();
                UpdateCachedMetadata(response);
                PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): resetPrinter succeeded.");
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"ResetPrinter failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        internal void SendDisplayTextBestEffort(string line1, string line2)
        {
            if (state != State.Running)
                return;

            client.TryDisplayText(line1, line2);
        }

        internal void SendClearDisplayBestEffort()
        {
            if (state != State.Running)
                return;

            client.TryClearDisplay();
        }

        public CashRegisterResult DoPayIn(PayInTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): DoPayIn requested (Sum={task?.Sum}).");
            return GetCashRegisterData();
        }

        public CashRegisterResult DoPayOut(PayOutTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): DoPayOut requested (Sum={task?.Sum}).");
            return GetCashRegisterData();
        }

#if SYRVE_API_V9
        public CashRegisterResult PrintText(PrintTextTask task, IUser cashier, IViewManager viewManager)
        {
            return ExecutePrintText(task);
        }
#else
        public CashRegisterResult PrintText(PrintTextTask task, IUser cashier)
        {
            return ExecutePrintText(task);
        }
#endif

        private CashRegisterResult ExecutePrintText(PrintTextTask task)
        {
            EnsureStarted();

            if (task?.Document?.Markup == null)
                return GetCashRegisterData();

            try
            {
                var lines = SyrveMarkupParser.Parse(task.Document.Markup, typedSettings.Font0Width);
                if (lines.Count == 0)
                    return GetCashRegisterData();

                var response = client.PrintNonFiscalDocument(lines);
                UpdateCachedMetadata(response);
                return BuildCashRegisterResult(response);
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"PrintText (printerNonFiscal) failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        public void OpenDrawer(IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            viewManager?.ChangeProgressBarMessage(Strings.ProgressOpeningDrawer);
            try
            {
                client.OpenDrawer();
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Error($"OpenDrawer failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        public bool IsDrawerOpened()
        {
            EnsureStarted();
            return false;
        }

        public CashRegisterResult GetCashRegisterData()
        {
            return CreateCashRegisterResult(
                totalIncomeSum: null,
                session: lastZRepNumber,
                serialNumber: lastSerialNumber ?? string.Empty,
                documentNumber: lastFiscalReceiptNumber,
                rtcDateTime: lastRtcDateTime ?? string.Empty);
        }

        public CashRegisterStatus GetCashRegisterStatus(GetCashRegisterStatusTask task)
        {
            EnsureStarted();
            try
            {
                var response = client.QueryPrinterStatus();
                UpdateCachedMetadata(response);
                return new CashRegisterStatus();
            }
            catch (EpsonProtocolException ex)
            {
                PluginContext.Log.Warn($"GetCashRegisterStatus failed [{ex.ErrorCode}]: {ex.Message}");
                throw new DeviceException(ex.Message, ex);
            }
        }

        public QueryInfoResult GetQueryInfo()
        {
            var commands = new List<SupportedCommand>
            {
                new SupportedCommand(CommandPrintZReport, Strings.MenuZReport),
                new SupportedCommand(CommandPrintXReport, Strings.MenuXReport),
                new SupportedCommand(CommandResetPrinter, Strings.MenuResetPrinter),
                new SupportedCommand(CommandQueryStatus, Strings.DirectIoQueryStatus)
            };

            return new QueryInfoResult(commands, false);
        }

#if SYRVE_API_V9
        public DirectIoResult DirectIo(DirectIoTask task, IUser cashier, IViewManager viewManager)
        {
            EnsureStarted();
            var cmd = task?.CommandCode ?? string.Empty;
            var message = ExecuteDirectIoCommand(cmd);
            return new DirectIoResult(null, new Dictionary<string, string> { { "Result", message } });
        }
#else
        public DirectIoResult DirectIo(DirectIoTask task, IUser cashier)
        {
            EnsureStarted();
            var cmd = task?.Command?.Name ?? string.Empty;
            var message = ExecuteDirectIoCommand(cmd);
            return new DirectIoResult(new Document(), message);
        }
#endif

        private string ExecuteDirectIoCommand(string commandName)
        {
            PluginContext.Log.Info($"Device '{DeviceName}' ({deviceId}): DirectIo '{commandName}' requested.");

            if (string.Equals(commandName, CommandResetPrinter, StringComparison.OrdinalIgnoreCase))
            {
                ExecuteResetPrinter();
                return Strings.ResetPrinterSuccessMessage;
            }

            if (string.Equals(commandName, CommandPrintZReport, StringComparison.OrdinalIgnoreCase))
            {
                ExecuteManualZReport();
                return Strings.ZReportSuccessMessage;
            }

            if (string.Equals(commandName, CommandPrintXReport, StringComparison.OrdinalIgnoreCase))
            {
                ExecuteManualXReport();
                return Strings.XReportSuccessMessage;
            }

            if (string.Equals(commandName, CommandQueryStatus, StringComparison.OrdinalIgnoreCase))
            {
                var response = client.QueryPrinterStatus();
                UpdateCachedMetadata(response);
                return $"OK (Serial={lastSerialNumber}, Status={response.Status})";
            }

            return string.Empty;
        }

        public void CustomerDisplayIdle(TimeSpan timeToIdle)
        {
            SendClearDisplayBestEffort();
        }

        public void CustomerDisplayText(CustomerDisplayTextTask task)
        {
            if (task == null)
                return;

            var line1 = CombineDisplayColumns(task.TopLeft, task.TopRight);
            var line2 = CombineDisplayColumns(task.BottomLeft, task.BottomRight);
            SendDisplayTextBestEffort(line1, line2);
        }

        public CashRegisterDriverParameters GetCashRegisterDriverParameters()
        {
            var font0Width = typedSettings.Font0Width;

            return new CashRegisterDriverParameters
            {
                CanPrintText = true,
                CanPrintBarcode = false,
                CanPrintLogo = false,
                CanPrintQRCode = false,
                CanUseFontSizes = true,
                Font0Width = font0Width,
                Font1Width = font0Width,
                Font2Width = font0Width,
                IsCancellationSupported = false,
                ZeroCashOnClose = true,
                IsBillTaskSupported = false,
                IsRegisterStatusSupported = true
            };
        }

        private string ExecuteSmartQrSlipPhase2(ChequeTask chequeTask, EpsonResponse fiscalResponse, IViewManager viewManager)
        {
            var info = fiscalResponse?.AddInfo;
            var serial = !string.IsNullOrWhiteSpace(info?.SerialNumber) ? info.SerialNumber : ResolveEffectiveSerialNumber();
            var zRep = info?.ZRepNumber ?? lastZRepNumber ?? 0;
            var docNum = info?.FiscalReceiptNumber ?? lastFiscalReceiptNumber ?? 0;
            var totalAmount = info?.FiscalReceiptAmount ?? Math.Abs(chequeTask.ResultSum);
            var isoDateTime = !string.IsNullOrWhiteSpace(info?.ReceiptIsoDateTime)
                ? info.ReceiptIsoDateTime
                : DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

            DateTime receiptDate;
            if (!DateTime.TryParse(isoDateTime, out receiptDate))
                receiptDate = DateTime.Now;

            string qrUrl = ResolveSmartReceiptQrUrl(serial, zRep, docNum, receiptDate, isoDateTime);

            var slipRequest = new EpsonQrSlipRequest
            {
                OrderNumber = chequeTask.OrderNumber,
                TableInfo = !string.IsNullOrWhiteSpace(chequeTask.TableNumberLocalized)
                    ? chequeTask.TableNumberLocalized
                    : (chequeTask.TableNumber > 0 ? string.Format(Strings.QrSlipTableFormat, chequeTask.TableNumber) : string.Empty),
                OperatorName = !string.IsNullOrWhiteSpace(chequeTask.CashierName)
                    ? string.Format(Strings.QrSlipOperatorFormat, chequeTask.CashierName)
                    : string.Empty,
                HeaderTitle = typedSettings.QrSlipHeader,
                SerialNumber = serial,
                ZRepNumber = zRep,
                FiscalReceiptNumber = docNum,
                ReceiptDateTimeDisplay = string.Format(Strings.QrSlipDateTimeFormat, receiptDate),
                TotalAmount = totalAmount,
                QrCodeUrl = qrUrl,
                QrCodeSize = typedSettings.QrCodeSize,
                LineWidth = typedSettings.Font0Width
            };

            try
            {
                viewManager?.ChangeProgressBarMessage(Strings.ProgressPrintingQrSlip);
                var orderLine = string.Format(Strings.QrSlipOrderNumberFormat, chequeTask.OrderNumber);
                var totalLine = string.Format(
                    System.Globalization.CultureInfo.CurrentCulture,
                    Strings.QrSlipTotalFormat,
                    totalAmount);

                client.PrintQrSlip(
                    slipRequest,
                    Strings.QrSlipSubtitle,
                    orderLine,
                    totalLine,
                    Strings.QrSlipScanPrompt,
                    Strings.QrSlipNonFiscalDisclaimer);

                PluginContext.Log.Info($"Smart QR slip printed for Order #{chequeTask.OrderNumber} (URL='{qrUrl ?? "-"}').");
            }
            catch (Exception ex)
            {
                // Phase 1 fiscalization ALREADY succeeded! Never throw DeviceException to avoid duplicating the fiscal receipt.
                PluginContext.Log.Error($"Smart QR slip (Phase 2) failed for Order #{chequeTask.OrderNumber}: {ex.Message}");
                PluginContext.Operations.AddErrorMessage(
                    string.Format(Strings.SmartQrSlipFailedWarningFormat, chequeTask.OrderNumber, ex.Message),
                    Strings.DeviceFriendlyName,
                    TimeSpan.FromSeconds(20));
            }

            return qrUrl;
        }

        private string ResolveSmartReceiptQrUrl(string serial, int zRep, int docNum, DateTime receiptDate, string isoDateTime)
        {
            var baseUrl = typedSettings.SmartReceiptBaseUrl;
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                var trimmed = baseUrl.TrimEnd('/');
                var sep = trimmed.Contains("?") ? "&" : "?";
                var compactDate = receiptDate.ToString("yyyyMMddTHHmmss", System.Globalization.CultureInfo.InvariantCulture);
                return $"{trimmed}{sep}sn={Uri.EscapeDataString(serial ?? string.Empty)}&z={zRep}&n={docNum}&d={compactDate}";
            }

            // Hybrid mode: no BaseUrl configured -> query Epson RT via directIO 9226 for Scontrinosmart URL
            var status = client.TryQueryEReceiptStatus(zRep, docNum, receiptDate);
            if (status != null && !string.IsNullOrWhiteSpace(status.FullDownloadUrl))
            {
                PluginContext.Log.Info($"Resolved Scontrinosmart URL via directIO 9226: {status.FullDownloadUrl}");
                return status.FullDownloadUrl;
            }

            PluginContext.Log.Warn($"Could not retrieve Scontrinosmart URL via directIO 9226 (Result='{status?.Result ?? "null"}'). QR code will be omitted on slip.");
            return null;
        }

        private void PersistReceiptMetadata(
            ChequeTask chequeTask,
            EpsonResponse response,
            ReceiptEmissionMode emissionMode = ReceiptEmissionMode.PaperStandard,
            string qrCodeUrl = null)
        {
            if (response?.AddInfo == null)
                return;

            var info = response.AddInfo;
            var record = new FiscalReceiptRecord
            {
                OrderId = chequeTask.OrderId,
                OrderNumber = chequeTask.OrderNumber,
                SerialNumber = !string.IsNullOrWhiteSpace(info.SerialNumber) ? info.SerialNumber : ResolveEffectiveSerialNumber(),
                ZRepNumber = info.ZRepNumber ?? lastZRepNumber ?? 0,
                FiscalReceiptNumber = info.FiscalReceiptNumber ?? 0,
                ReceiptIsoDateTime = !string.IsNullOrWhiteSpace(info.ReceiptIsoDateTime)
                    ? info.ReceiptIsoDateTime
                    : DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
                FiscalReceiptAmount = info.FiscalReceiptAmount ?? Math.Abs(chequeTask.ResultSum),
                EmissionMode = emissionMode.ToString(),
                QrCodeUrl = qrCodeUrl
            };

            receiptStore.SaveRecord(record);
            PluginContext.Log.Info(
                $"Persisted fiscal quadruple: Order=#{record.OrderNumber}, Serial={record.SerialNumber}, " +
                $"Z={record.ZRepNumber:0000}, Doc={record.FiscalReceiptNumber:0000}, Amount={record.FiscalReceiptAmount:0.00}, Mode={record.EmissionMode}.");
        }

        private void UpdateCachedMetadata(EpsonResponse response)
        {
            if (response?.AddInfo == null)
                return;

            if (!string.IsNullOrWhiteSpace(response.AddInfo.SerialNumber))
                lastSerialNumber = response.AddInfo.SerialNumber;
            if (response.AddInfo.ZRepNumber.HasValue)
                lastZRepNumber = response.AddInfo.ZRepNumber;
            if (response.AddInfo.FiscalReceiptNumber.HasValue)
                lastFiscalReceiptNumber = response.AddInfo.FiscalReceiptNumber;
            if (!string.IsNullOrWhiteSpace(response.AddInfo.ReceiptIsoDateTime))
                lastRtcDateTime = response.AddInfo.ReceiptIsoDateTime;
        }

        private CashRegisterResult BuildCashRegisterResult(EpsonResponse response)
        {
            var info = response?.AddInfo;
            return CreateCashRegisterResult(
                totalIncomeSum: info?.FiscalReceiptAmount,
                session: info?.ZRepNumber ?? lastZRepNumber,
                serialNumber: info?.SerialNumber ?? lastSerialNumber ?? string.Empty,
                documentNumber: info?.FiscalReceiptNumber ?? lastFiscalReceiptNumber,
                rtcDateTime: info?.ReceiptIsoDateTime ?? lastRtcDateTime ?? string.Empty);
        }

        private static CashRegisterResult CreateCashRegisterResult(
            decimal? totalIncomeSum,
            int? session,
            string serialNumber,
            int? documentNumber,
            string rtcDateTime)
        {
            return new CashRegisterResult(
                cashSum: null,
                totalIncomeSum: totalIncomeSum,
                session: session,
                serialNumber: serialNumber ?? string.Empty,
#if SYRVE_API_V9
                documentNumber: documentNumber?.ToString(System.Globalization.CultureInfo.InvariantCulture),
#else
                documentNumber: documentNumber,
#endif
                saleNumber: documentNumber,
                billNumber: null,
                rtcDateTime: rtcDateTime ?? string.Empty,
                fnSerialNumber: serialNumber,
                documentSign: null,
                nearPaperEnd: null);
        }

        private static string CombineDisplayColumns(string left, string right)
        {
            left = (left ?? string.Empty).Trim();
            right = (right ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(right))
                return left;
            if (string.IsNullOrEmpty(left))
                return right.PadLeft(20);

            if (left.Length + right.Length + 1 <= 20)
                return left + new string(' ', 20 - left.Length - right.Length) + right;

            var maxLeft = Math.Max(1, 20 - right.Length - 1);
            var trimmedLeft = left.Length > maxLeft ? left.Substring(0, maxLeft) : left;
            return trimmedLeft + " " + right;
        }

        private string CheckInactivePeriodAtStartup()
        {
            try
            {
                var rtStatus = client.QueryRtStatus();
                var info = rtStatus?.AddInfo;
                isInInactivePeriod = info?.RtNoWorkingPeriod == true;

                PluginContext.Log.Info(
                    $"Epson RT status at startup: Type={info?.RtType}, Main={info?.RtMainStatus}, Sub={info?.RtSubStatus}, " +
                    $"DailyOpen={info?.RtDailyOpen}, NoWorkingPeriod={info?.RtNoWorkingPeriod}, TrainingMode={info?.RtTrainingMode}.");

                if (isInInactivePeriod)
                {
                    PluginContext.Log.Warn("Epson RT printer is in INACTIVE PERIOD (rtNoWorkingPeriod=1). Fiscal Z-report is required before issuing receipts.");
                    PluginContext.Operations.AddErrorMessage(
                        Strings.InactivePeriodStartupWarning,
                        Strings.DeviceFriendlyName,
                        TimeSpan.FromSeconds(60));
                }

                return info?.RtType;
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"Epson RT status check at startup skipped/failed: {ex.Message}");
                return null;
            }
        }

        private void CheckAndHandleInactivePeriodBeforeReceipt(IViewManager viewManager)
        {
            try
            {
                var rtStatus = client.QueryRtStatus();
                isInInactivePeriod = rtStatus?.AddInfo?.RtNoWorkingPeriod == true;
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"Epson RT pre-receipt inactive period check failed: {ex.Message}");
                return;
            }

            if (!isInInactivePeriod)
                return;

            PluginContext.Log.Warn("Epson RT printer is in INACTIVE PERIOD (rtNoWorkingPeriod=1) during receipt emission.");

            if (viewManager == null)
            {
                throw new DeviceException(Strings.InactivePeriodRequiredError);
            }

            var runZReportNow = viewManager.ShowYesNoPopup(
                Strings.InactivePeriodPopupTitle,
                Strings.InactivePeriodPopupMessage,
                Strings.InactivePeriodRunZButton,
                Strings.CancelButton);

            if (!runZReportNow)
            {
                throw new DeviceException(Strings.InactivePeriodRequiredError);
            }

            viewManager.ChangeProgressBarMessage(Strings.ProgressPrintingZReport);
            ExecuteManualZReport();
        }

        private string ResolveEffectiveSerialNumber()
        {
            if (!string.IsNullOrWhiteSpace(lastSerialNumber))
                return lastSerialNumber;

            if (!string.IsNullOrWhiteSpace(typedSettings.FiscalSerialNumber))
                return typedSettings.FiscalSerialNumber;

            return receiptStore.GetLastKnownSerialNumber() ?? string.Empty;
        }

        private void EnsureStarted()
        {
            if (state != State.Running)
                throw new DeviceNotStartedException(Strings.DeviceNotStarted);
        }
    }
}
