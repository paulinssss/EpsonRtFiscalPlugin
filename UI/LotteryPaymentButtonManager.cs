using System;
using System.Runtime.Remoting;
using Resto.Front.Api.Data.Orders;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Mapping;
using Resto.Front.Api.EpsonRtFiscalPlugin.Services;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.UI
{
    /// <summary>
    /// Adds a touchscreen button on SyrveFront's Payment Screen to enter, edit or remove
    /// the Italian Receipt Lottery code (8 alphanumeric characters) for the current order.
    /// </summary>
    internal sealed class LotteryPaymentButtonManager : IDisposable
    {
        // Ticket / barcode icon geometry (WPF Path syntax)
        private const string LotteryIconGeometry =
            "M2,6H22V10A2,2 0 0,0 20,12A2,2 0 0,0 22,14V18H2V14A2,2 0 0,0 4,12A2,2 0 0,0 2,10V6M7,9V15H9V9H7M11,9V15H13V9H11M15,9V15H17V9H15Z";

        private readonly LotteryCodeStore lotteryStore;
        private readonly object syncRoot = new object();

        private Guid buttonId;
        private IDisposable buttonRegistration;
        private IDisposable navigatingSubscription;

        public LotteryPaymentButtonManager(LotteryCodeStore lotteryStore)
        {
            this.lotteryStore = lotteryStore ?? throw new ArgumentNullException(nameof(lotteryStore));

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
                    PluginContext.Operations.UpdatePaymentScreenButtonState(
                        buttonId,
                        Strings.LotteryButtonDefault,
                        null,
                        true,
                        LotteryIconGeometry);
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"LotteryPaymentButtonManager: failed to refresh caption: {ex.Message}");
                }
            }
        }

        private void RegisterButton()
        {
            var result = PluginContext.Operations.AddButtonToPaymentScreen(
                Strings.LotteryButtonDefault,
                false,
                true,
                x => OnButtonClicked(x.order, x.os, x.vm),
                LotteryIconGeometry);

            buttonId = result.buttonId;
            buttonRegistration = result.buttonRegistration;
        }

        private void SyncButtonForOrder(IOrder order, IOperationService os)
        {
            if (buttonId == Guid.Empty || order == null || os == null)
                return;

            try
            {
                var existing = lotteryStore.Get(order.Id);
                UpdateButtonVisualState(os, existing);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"LotteryPaymentButtonManager: failed to sync button state: {ex.Message}");
            }
        }

        private void OnButtonClicked(IOrder order, IOperationService os, IViewManager vm)
        {
            if (order == null || vm == null)
                return;

            try
            {
                var currentCode = lotteryStore.Get(order.Id) ?? string.Empty;
                var input = vm.ShowKeyboard(
                    Strings.LotteryPopupTitle,
                    currentCode,
                    false,
                    8,
                    true,
                    false,
                    Strings.OkButton,
                    Strings.CancelButton);

                if (input == null)
                    return; // operator cancelled

                if (string.IsNullOrWhiteSpace(input))
                {
                    lotteryStore.Set(order.Id, null);
                    UpdateButtonVisualState(os, null);
                    PluginContext.Log.Info($"LotteryPaymentButtonManager: cleared lottery code for order {order.Id}.");
                    return;
                }

                var normalized = EpsonTaskMapper.NormalizeAndValidateLotteryCode(input);
                if (string.IsNullOrEmpty(normalized))
                {
                    vm.ShowErrorPopup(Strings.LotteryInvalidTitle, Strings.LotteryInvalidMessage);
                    return;
                }

                lotteryStore.Set(order.Id, normalized);
                UpdateButtonVisualState(os, normalized);
                PluginContext.Log.Info($"LotteryPaymentButtonManager: set lottery code '{normalized}' for order {order.Id}.");
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"LotteryPaymentButtonManager: error handling click: {ex}");
                vm.ShowErrorPopup(Strings.ErrorTitle, ex.Message);
            }
        }

        private void UpdateButtonVisualState(IOperationService os, string code)
        {
            if (buttonId == Guid.Empty || os == null)
                return;

            var hasCode = !string.IsNullOrEmpty(code);
            var caption = hasCode
                ? string.Format(Strings.LotteryButtonSetFormat, code)
                : Strings.LotteryButtonDefault;

            os.UpdatePaymentScreenButtonState(buttonId, caption, hasCode, true, LotteryIconGeometry);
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
