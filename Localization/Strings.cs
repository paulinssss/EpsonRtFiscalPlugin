using System;
using System.Globalization;
using System.Resources;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Localization
{
    internal static class Strings
    {
        private static readonly ResourceManager ResourceManager = new ResourceManager(
            "Resto.Front.Api.EpsonRtFiscalPlugin.Localization.Resources",
            typeof(Strings).Assembly);

        private static CultureInfo currentCultureOverride;

        public static void SetCulture(CultureInfo culture)
        {
            currentCultureOverride = culture;
        }

        private static CultureInfo ResolveCulture()
        {
            var culture = currentCultureOverride ?? CultureInfo.CurrentUICulture ?? CultureInfo.CurrentCulture;
            if (culture != null && culture.TwoLetterISOLanguageName.Equals("it", StringComparison.OrdinalIgnoreCase))
            {
                return culture.Name.Equals("it-IT", StringComparison.OrdinalIgnoreCase)
                    ? culture
                    : CultureInfo.GetCultureInfo("it-IT");
            }

            return culture ?? CultureInfo.InvariantCulture;
        }

        private static string Get(string key) => ResourceManager.GetString(key, ResolveCulture()) ?? key;

        // Device identity & states
        public static string DeviceFriendlyName => Get(nameof(DeviceFriendlyName));
        public static string FactoryDescription => Get(nameof(FactoryDescription));
        public static string DeviceNotStarted => Get(nameof(DeviceNotStarted));
        public static string StatusRunning => Get(nameof(StatusRunning));
        public static string StatusStopped => Get(nameof(StatusStopped));
        public static string StatusFaulted => Get(nameof(StatusFaulted));
        public static string StatusInactivePeriod => Get(nameof(StatusInactivePeriod));

        // Common dialog buttons
        public static string ErrorTitle => Get(nameof(ErrorTitle));
        public static string OkButton => Get(nameof(OkButton));
        public static string CancelButton => Get(nameof(CancelButton));
        public static string YesButton => Get(nameof(YesButton));
        public static string NoButton => Get(nameof(NoButton));

        // Progress messages
        public static string ProgressPrintingReceipt => Get(nameof(ProgressPrintingReceipt));
        public static string ProgressPrintingVoid => Get(nameof(ProgressPrintingVoid));
        public static string ProgressPrintingRefund => Get(nameof(ProgressPrintingRefund));
        public static string ProgressPrintingXReport => Get(nameof(ProgressPrintingXReport));
        public static string ProgressPrintingZReport => Get(nameof(ProgressPrintingZReport));
        public static string ProgressOpeningDrawer => Get(nameof(ProgressOpeningDrawer));
        public static string ProgressResettingPrinter => Get(nameof(ProgressResettingPrinter));

        // Settings labels
        public static string SettingHostLabel => Get(nameof(SettingHostLabel));
        public static string SettingPortLabel => Get(nameof(SettingPortLabel));
        public static string SettingSerialNumberLabel => Get(nameof(SettingSerialNumberLabel));
        public static string SettingUseHttpsLabel => Get(nameof(SettingUseHttpsLabel));
        public static string SettingIgnoreSslLabel => Get(nameof(SettingIgnoreSslLabel));
        public static string SettingTimeoutLabel => Get(nameof(SettingTimeoutLabel));
        public static string SettingOperatorLabel => Get(nameof(SettingOperatorLabel));
        public static string SettingDefaultDepartmentLabel => Get(nameof(SettingDefaultDepartmentLabel));
        public static string SettingFontWidthLabel => Get(nameof(SettingFontWidthLabel));
        public static string SettingOpenDrawerOnCashLabel => Get(nameof(SettingOpenDrawerOnCashLabel));
        public static string SettingUseNdcRefundModeLabel => Get(nameof(SettingUseNdcRefundModeLabel));
        public static string SettingEnableLiveOrderDisplayLabel => Get(nameof(SettingEnableLiveOrderDisplayLabel));
        public static string SettingAutoResetLabel => Get(nameof(SettingAutoResetLabel));
        public static string SettingLogXmlLabel => Get(nameof(SettingLogXmlLabel));

        // Default payment type labels
        public static string PaymentCash => Get(nameof(PaymentCash));
        public static string PaymentCheck => Get(nameof(PaymentCheck));
        public static string PaymentCard => Get(nameof(PaymentCard));
        public static string PaymentDebitCard => Get(nameof(PaymentDebitCard));
        public static string PaymentCreditCard => Get(nameof(PaymentCreditCard));
        public static string PaymentDigitalApp => Get(nameof(PaymentDigitalApp));
        public static string PaymentTicket => Get(nameof(PaymentTicket));
        public static string PaymentMultipleTickets => Get(nameof(PaymentMultipleTickets));
        public static string PaymentNotPaid => Get(nameof(PaymentNotPaid));
        public static string PaymentNotPaidInvoice => Get(nameof(PaymentNotPaidInvoice));
        public static string PaymentMultiPurposeVoucher => Get(nameof(PaymentMultiPurposeVoucher));

        // Receipt adjustment labels
        public static string ReceiptItemDiscount => Get(nameof(ReceiptItemDiscount));
        public static string ReceiptItemSurcharge => Get(nameof(ReceiptItemSurcharge));
        public static string ReceiptSubtotalDiscount => Get(nameof(ReceiptSubtotalDiscount));
        public static string ReceiptSubtotalSurcharge => Get(nameof(ReceiptSubtotalSurcharge));

        // Receipt Lottery
        public static string LotteryButtonDefault => Get(nameof(LotteryButtonDefault));
        public static string LotteryButtonSetFormat => Get(nameof(LotteryButtonSetFormat));
        public static string LotteryPopupTitle => Get(nameof(LotteryPopupTitle));
        public static string LotteryInvalidTitle => Get(nameof(LotteryInvalidTitle));
        public static string LotteryInvalidMessage => Get(nameof(LotteryInvalidMessage));

        // Plugins Menu & DirectIo
        public static string MenuZReport => Get(nameof(MenuZReport));
        public static string MenuXReport => Get(nameof(MenuXReport));
        public static string MenuResetPrinter => Get(nameof(MenuResetPrinter));
        public static string DirectIoQueryStatus => Get(nameof(DirectIoQueryStatus));
        public static string ConfirmZReportTitle => Get(nameof(ConfirmZReportTitle));
        public static string ConfirmZReportMessage => Get(nameof(ConfirmZReportMessage));
        public static string ZReportSuccessMessage => Get(nameof(ZReportSuccessMessage));
        public static string XReportSuccessMessage => Get(nameof(XReportSuccessMessage));
        public static string ResetPrinterSuccessMessage => Get(nameof(ResetPrinterSuccessMessage));

        // Customer display messages
        public static string DisplayWelcomeLine1 => Get(nameof(DisplayWelcomeLine1));
        public static string DisplayWelcomeLine2 => Get(nameof(DisplayWelcomeLine2));
        public static string DisplayGoodbyeLine1 => Get(nameof(DisplayGoodbyeLine1));
        public static string DisplayGoodbyeLine2 => Get(nameof(DisplayGoodbyeLine2));
        public static string DisplayTotalPrefix => Get(nameof(DisplayTotalPrefix));
        public static string DisplayCustomerAdded => Get(nameof(DisplayCustomerAdded));
        public static string DisplayXReportLine1 => Get(nameof(DisplayXReportLine1));
        public static string DisplayXReportLine2 => Get(nameof(DisplayXReportLine2));
        public static string DisplayZReportLine1 => Get(nameof(DisplayZReportLine1));
        public static string DisplayZReportLine2 => Get(nameof(DisplayZReportLine2));

        // Refund / Void dialogs
        public static string RefundSelectReceiptTitle => Get(nameof(RefundSelectReceiptTitle));
        public static string RefundRecentItemFormat => Get(nameof(RefundRecentItemFormat));
        public static string RefundManualEntryOption => Get(nameof(RefundManualEntryOption));
        public static string RefundEnterZNumberTitle => Get(nameof(RefundEnterZNumberTitle));
        public static string RefundEnterReceiptNumberTitle => Get(nameof(RefundEnterReceiptNumberTitle));
        public static string RefundEnterDateTitle => Get(nameof(RefundEnterDateTitle));
        public static string RefundEnterSerialTitle => Get(nameof(RefundEnterSerialTitle));
        public static string RefundModeTitle => Get(nameof(RefundModeTitle));
        public static string RefundModeMessage => Get(nameof(RefundModeMessage));
        public static string RefundModeFullVoidButton => Get(nameof(RefundModeFullVoidButton));
        public static string RefundModePartialButton => Get(nameof(RefundModePartialButton));
        public static string RefundCancelledByOperator => Get(nameof(RefundCancelledByOperator));

        // Errors
        public static string ErrorRefundReferenceMissing => Get(nameof(ErrorRefundReferenceMissing));
        public static string ErrorPaperEmpty => Get(nameof(ErrorPaperEmpty));
        public static string ErrorCoverOpen => Get(nameof(ErrorCoverOpen));
        public static string ErrorPrinterErrorFormat => Get(nameof(ErrorPrinterErrorFormat));
        public static string ErrorNoAnswer => Get(nameof(ErrorNoAnswer));
        public static string ErrorHttpFormat => Get(nameof(ErrorHttpFormat));
        public static string ErrorGenericFormat => Get(nameof(ErrorGenericFormat));
        public static string ErrorUnmappedVatFormat => Get(nameof(ErrorUnmappedVatFormat));

        // RT Inactive Period
        public static string InactivePeriodPopupTitle => Get(nameof(InactivePeriodPopupTitle));
        public static string InactivePeriodPopupMessage => Get(nameof(InactivePeriodPopupMessage));
        public static string InactivePeriodRunZButton => Get(nameof(InactivePeriodRunZButton));
        public static string InactivePeriodStartupWarning => Get(nameof(InactivePeriodStartupWarning));
        public static string InactivePeriodRequiredError => Get(nameof(InactivePeriodRequiredError));

        // Smart E-Receipt & QR Slip
        public static string SettingEmissionModeLabel => Get(nameof(SettingEmissionModeLabel));
        public static string EmissionModePaperLabel => Get(nameof(EmissionModePaperLabel));
        public static string EmissionModeDigitalOnlyLabel => Get(nameof(EmissionModeDigitalOnlyLabel));
        public static string EmissionModeSmartQrLabel => Get(nameof(EmissionModeSmartQrLabel));
        public static string SettingSmartBaseUrlLabel => Get(nameof(SettingSmartBaseUrlLabel));
        public static string SettingQrCodeSizeLabel => Get(nameof(SettingQrCodeSizeLabel));
        public static string SettingQrSlipHeaderLabel => Get(nameof(SettingQrSlipHeaderLabel));
        public static string SmartButtonPaper => Get(nameof(SmartButtonPaper));
        public static string SmartButtonSmartQr => Get(nameof(SmartButtonSmartQr));
        public static string ProgressPrintingSmartReceipt => Get(nameof(ProgressPrintingSmartReceipt));
        public static string ProgressPrintingQrSlip => Get(nameof(ProgressPrintingQrSlip));
        public static string QrSlipDefaultHeader => Get(nameof(QrSlipDefaultHeader));
        public static string QrSlipOrderNumberFormat => Get(nameof(QrSlipOrderNumberFormat));
        public static string QrSlipTableFormat => Get(nameof(QrSlipTableFormat));
        public static string QrSlipOperatorFormat => Get(nameof(QrSlipOperatorFormat));
        public static string QrSlipSubtitle => Get(nameof(QrSlipSubtitle));
        public static string QrSlipDateTimeFormat => Get(nameof(QrSlipDateTimeFormat));
        public static string QrSlipTotalFormat => Get(nameof(QrSlipTotalFormat));
        public static string QrSlipScanPrompt => Get(nameof(QrSlipScanPrompt));
        public static string QrSlipNonFiscalDisclaimer => Get(nameof(QrSlipNonFiscalDisclaimer));
        public static string SmartQrSlipFailedWarningFormat => Get(nameof(SmartQrSlipFailedWarningFormat));
        public static string SmartReceiptFallbackToPaperWarning => Get(nameof(SmartReceiptFallbackToPaperWarning));
    }
}
