using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Resto.Front.Api.Data.Device.Tasks;
using Resto.Front.Api.Data.View;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;
using Resto.Front.Api.EpsonRtFiscalPlugin.Storage;
using Resto.Front.Api.Exceptions;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Devices
{
    /// <summary>
    /// Resolves the original fiscal quadruple for full voids (annulli) and partial refunds (resi),
    /// using the local JSON store first and falling back to native SyrveFront touchscreen popups.
    /// </summary>
    internal sealed class RefundReferenceResolver
    {
        private readonly FiscalReceiptStore store;
        private readonly Func<string> getDefaultSerialNumber;

        public RefundReferenceResolver(FiscalReceiptStore store, Func<string> getDefaultSerialNumber)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.getDefaultSerialNumber = getDefaultSerialNumber ?? (() => string.Empty);
        }

        public EpsonRefundReference Resolve(ChequeTask chequeTask, IViewManager viewManager)
        {
            if (chequeTask == null)
                throw new ArgumentNullException(nameof(chequeTask));

            var refundAmount = Math.Abs(chequeTask.ResultSum);
            var stored = store.FindForOrder(chequeTask.OrderId, chequeTask.OrderNumber, chequeTask.CancellingSaleNumber);

            if (stored != null)
            {
                var mode = DetermineRefundMode(chequeTask, stored.FiscalReceiptAmount, refundAmount);
                var effectiveSerial = !string.IsNullOrWhiteSpace(stored.SerialNumber)
                    ? stored.SerialNumber
                    : (getDefaultSerialNumber() ?? string.Empty);

                PluginContext.Log.Info(
                    $"RefundReferenceResolver: matched stored receipt Z={stored.ZRepNumber:0000}, Doc={stored.FiscalReceiptNumber:0000}, " +
                    $"Date={stored.GetFiscalDateOrDefault():ddMMyyyy}, Serial={effectiveSerial}, Mode={mode}.");

                return new EpsonRefundReference
                {
                    ZRepNumber = stored.ZRepNumber,
                    FiscalReceiptNumber = stored.FiscalReceiptNumber,
                    FiscalReceiptDate = stored.GetFiscalDateOrDefault(),
                    SerialNumber = effectiveSerial,
                    Mode = mode
                };
            }

            if (viewManager == null)
            {
                throw new DeviceException(Strings.ErrorRefundReferenceMissing);
            }

            return PromptOperatorForReference(chequeTask, refundAmount, viewManager);
        }

        private static FiscalRefundMode DetermineRefundMode(ChequeTask chequeTask, decimal originalAmount, decimal refundAmount)
        {
            if (chequeTask.IsProductRefund)
                return FiscalRefundMode.PartialRefund;

            // Syrve "Full Refund" (IsRefund=true, IsProductRefund=false) always triggers
            // an automatic fiscal void (Documento commerciale emesso per annullamento)
            // unless the refunded amount is strictly less than the original receipt total.
            if (originalAmount > 0m && refundAmount > 0m && refundAmount < originalAmount - 0.01m)
                return FiscalRefundMode.PartialRefund;

            return FiscalRefundMode.FullVoid;
        }

        private EpsonRefundReference PromptOperatorForReference(
            ChequeTask chequeTask,
            decimal refundAmount,
            IViewManager viewManager)
        {
            var recent = store.GetRecent(10);
            if (recent.Count > 0)
            {
                var options = recent
                    .Select(r => string.Format(
                        CultureInfo.CurrentCulture,
                        Strings.RefundRecentItemFormat,
                        r.ZRepNumber,
                        r.FiscalReceiptNumber,
                        r.GetFiscalDateOrDefault(),
                        r.FiscalReceiptAmount))
                    .ToList();
                options.Add(Strings.RefundManualEntryOption);

                var selectedIdx = viewManager.ShowChooserPopup(
                    Strings.RefundSelectReceiptTitle,
                    options,
                    0,
                    ButtonWidth.Wide,
                    Strings.CancelButton);

                if (selectedIdx < 0)
                    throw new DeviceException(Strings.RefundCancelledByOperator);

                if (selectedIdx < recent.Count)
                {
                    var picked = recent[selectedIdx];
                    var mode = DetermineRefundMode(chequeTask, picked.FiscalReceiptAmount, refundAmount);
                    return new EpsonRefundReference
                    {
                        ZRepNumber = picked.ZRepNumber,
                        FiscalReceiptNumber = picked.FiscalReceiptNumber,
                        FiscalReceiptDate = picked.GetFiscalDateOrDefault(),
                        SerialNumber = picked.SerialNumber,
                        Mode = mode
                    };
                }
            }

            // Manual entry via SyrveFront native touchscreen dialogs
            var zInput = viewManager.ShowInputDialog(
                Strings.RefundEnterZNumberTitle,
                InputDialogTypes.Number,
                null,
                Strings.OkButton,
                Strings.CancelButton) as NumberInputDialogResult;

            if (zInput == null)
                throw new DeviceException(Strings.RefundCancelledByOperator);

            var docInput = viewManager.ShowInputDialog(
                Strings.RefundEnterReceiptNumberTitle,
                InputDialogTypes.Number,
                null,
                Strings.OkButton,
                Strings.CancelButton) as NumberInputDialogResult;

            if (docInput == null)
                throw new DeviceException(Strings.RefundCancelledByOperator);

            var dateInput = viewManager.ShowDateNumpadPopup(
                DateTime.Today,
                Strings.RefundEnterDateTitle,
                Strings.OkButton,
                Strings.CancelButton);

            if (!dateInput.HasValue)
                throw new DeviceException(Strings.RefundCancelledByOperator);

            var defaultSerial = getDefaultSerialNumber() ?? store.GetLastKnownSerialNumber() ?? string.Empty;
            var serialInput = viewManager.ShowKeyboard(
                Strings.RefundEnterSerialTitle,
                defaultSerial,
                false,
                11,
                true,
                false,
                Strings.OkButton,
                Strings.CancelButton);

            if (serialInput == null)
                throw new DeviceException(Strings.RefundCancelledByOperator);

            var refundMode = chequeTask.IsProductRefund
                ? FiscalRefundMode.PartialRefund
                : FiscalRefundMode.FullVoid;

            return new EpsonRefundReference
            {
                ZRepNumber = zInput.Number,
                FiscalReceiptNumber = docInput.Number,
                FiscalReceiptDate = dateInput.Value,
                SerialNumber = string.IsNullOrWhiteSpace(serialInput) ? "ND" : serialInput.Trim().ToUpperInvariant(),
                Mode = refundMode
            };
        }
    }
}
