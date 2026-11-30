using System;
using System.Runtime.Remoting;
using Resto.Front.Api.Data.Orders;
using Resto.Front.Api.EpsonRtFiscalPlugin.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;
using Resto.Front.Api.EpsonRtFiscalPlugin.Services;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.UI
{
    /// <summary>
    /// Adds a 1-tap touchscreen toggle button on SyrveFront's Payment Screen to switch
    /// between Paper Standard and Smart QR Receipt for the current order (no extra popups).
    /// </summary>
    internal sealed class SmartReceiptPaymentButtonManager : IDisposable
    {
        // QR Code icon geometry (WPF Path syntax)
        private const string QrIconGeometry =
            "M3,3H11V11H3V3M5,5V9H9V5H5M13,3H21V11H13V3M15,5V9H19V5H15M3,13H11V21H3V13M5,15V19H9V15H5M13,13H15V15H13V13M17,13H21V15H17V13M13,17H17V21H13V17M19,17H21V21H19V17Z";

        private readonly ActiveRegisterRegistry registerRegistry;
        private readonly ReceiptEmissionOverrideStore overrideStore;
        private readonly object syncRoot = new object();

        private Guid buttonId;
        private IDisposable buttonRegistration;
        private IDisposable navigatingSubscription;

        public SmartReceiptPaymentButtonManager(
            ActiveRegisterRegistry registerRegistry,
            ReceiptEmissionOverrideStore overrideStore)
        {
            this.registerRegistry = registerRegistry ?? throw new ArgumentNullException(nameof(registerRegistry));
            this.overrideStore = overrideStore ?? throw new ArgumentNullException(nameof(overrideStore));

            RegisterButton();

            navigatingSubscription = PluginContext.Notifications.NavigatingToPaymentScreen
                .Subscribe(x => SyncButtonForOrder(x.order, x.os));
        }

        public void RefreshLanguage()
        {
            lock (syncRoot)
            {
                if (buttonId == Guid.Empty)
                    return;

                try
                {
                    var mode = GetDefaultMode();
                    var isSmart = IsSmartMode(mode);
                    var caption = isSmart ? Strings.SmartButtonSmartQr : Strings.SmartButtonPaper;
                    PluginContext.Operations.UpdatePaymentScreenButtonState(buttonId, caption, isSmart, true, QrIconGeometry);
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"SmartReceiptPaymentButtonManager: failed to refresh caption: {ex.Message}");
                }
            }
        }

        private void RegisterButton()
        {
            var initialMode = GetDefaultMode();
            var isSmart = IsSmartMode(initialMode);
            var caption = isSmart ? Strings.SmartButtonSmartQr : Strings.SmartButtonPaper;

            var result = PluginContext.Operations.AddButtonToPaymentScreen(
                caption,
                isSmart,
                true,
                x => OnButtonClicked(x.order, x.os),
                QrIconGeometry);

            buttonId = result.buttonId;
            buttonRegistration = result.buttonRegistration;
        }

        private void SyncButtonForOrder(IOrder order, IOperationService os)
        {
            if (buttonId == Guid.Empty || order == null || os == null)
                return;

            try
            {
                var effectiveMode = overrideStore.Get(order.Id) ?? GetDefaultMode();
                UpdateButtonVisualState(os, effectiveMode);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"SmartReceiptPaymentButtonManager: failed to sync button state: {ex.Message}");
            }
        }

        private void OnButtonClicked(IOrder order, IOperationService os)
        {
            if (order == null || os == null)
                return;

            try
            {
                var currentMode = overrideStore.Get(order.Id) ?? GetDefaultMode();
                var nextMode = IsSmartMode(currentMode)
                    ? ReceiptEmissionMode.PaperStandard
                    : ReceiptEmissionMode.DigitalSmartWithQrSlip;

                overrideStore.Set(order.Id, nextMode);
                UpdateButtonVisualState(os, nextMode);

                PluginContext.Log.Info($"SmartReceiptPaymentButtonManager: toggled order {order.Id} emission mode to {nextMode}.");
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"SmartReceiptPaymentButtonManager: error toggling emission mode: {ex}");
            }
        }

        private ReceiptEmissionMode GetDefaultMode()
        {
            var register = registerRegistry.GetPrimaryRunning();
            return register?.DefaultEmissionMode ?? ReceiptEmissionMode.PaperStandard;
        }

        private static bool IsSmartMode(ReceiptEmissionMode mode)
        {
            return mode == ReceiptEmissionMode.DigitalSmartWithQrSlip
                   || mode == ReceiptEmissionMode.DigitalSmartOnly;
        }

        private void UpdateButtonVisualState(IOperationService os, ReceiptEmissionMode mode)
        {
            if (buttonId == Guid.Empty || os == null)
                return;

            var isSmart = IsSmartMode(mode);
            var caption = isSmart ? Strings.SmartButtonSmartQr : Strings.SmartButtonPaper;
            os.UpdatePaymentScreenButtonState(buttonId, caption, isSmart, true, QrIconGeometry);
        }

        public void Dispose()
        {
            SafeDispose(navigatingSubscription);
            SafeDispose(buttonRegistration);
        }

        private static void SafeDispose(IDisposable disposable)
        {
            if (disposable == null)
                return;

            try
            {
                disposable.Dispose();
            }
            catch (RemotingException)
            {
                // Host connection already closed
            }
            catch (Exception)
            {
                // Ignore
            }
        }
    }
}
