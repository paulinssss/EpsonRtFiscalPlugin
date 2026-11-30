using System;
using System.Collections.Generic;
using System.Runtime.Remoting;
using Resto.Front.Api.EpsonRtFiscalPlugin.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.UI
{
    /// <summary>
    /// Exposes manual Epson RT operations in SyrveFront's Plugins Menu:
    /// - Manual Daily Fiscal Closure (Z-Report)
    /// - X-Report
    /// - Reset Printer (recovery from stuck state)
    /// </summary>
    internal sealed class PluginsMenuManager : IDisposable
    {
        private readonly ActiveRegisterRegistry registerRegistry;
        private readonly List<IDisposable> registrations = new List<IDisposable>();
        private readonly object syncRoot = new object();

        public PluginsMenuManager(ActiveRegisterRegistry registerRegistry)
        {
            this.registerRegistry = registerRegistry ?? throw new ArgumentNullException(nameof(registerRegistry));
            RegisterMenuButtons();
        }

        public void RefreshLabels()
        {
            lock (syncRoot)
            {
                DisposeRegistrations();
                RegisterMenuButtons();
            }
        }

        private void RegisterMenuButtons()
        {
            registrations.Add(PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuZReport,
                x => OnManualZReportClicked(x.vm)));

            registrations.Add(PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuXReport,
                x => OnManualXReportClicked(x.vm)));

            registrations.Add(PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuResetPrinter,
                x => OnResetPrinterClicked(x.vm)));
        }

        private void OnManualZReportClicked(IViewManager vm)
        {
            var register = GetActiveRegisterOrAlert(vm);
            if (register == null)
                return;

            var confirmed = vm.ShowYesNoPopup(
                Strings.ConfirmZReportTitle,
                Strings.ConfirmZReportMessage,
                Strings.YesButton,
                Strings.NoButton);

            if (!confirmed)
                return;

            try
            {
                vm.ChangeProgressBarMessage(Strings.ProgressPrintingZReport);
                register.ExecuteManualZReport();
                PluginContext.Operations.AddNotificationMessage(
                    Strings.ZReportSuccessMessage,
                    Strings.DeviceFriendlyName,
                    TimeSpan.FromSeconds(10));
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Manual Z-Report failed: {ex}");
                vm.ShowErrorPopup(Strings.ErrorTitle, ex.Message);
            }
        }

        private void OnManualXReportClicked(IViewManager vm)
        {
            var register = GetActiveRegisterOrAlert(vm);
            if (register == null)
                return;

            try
            {
                vm.ChangeProgressBarMessage(Strings.ProgressPrintingXReport);
                register.ExecuteManualXReport();
                PluginContext.Operations.AddNotificationMessage(
                    Strings.XReportSuccessMessage,
                    Strings.DeviceFriendlyName,
                    TimeSpan.FromSeconds(8));
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Manual X-Report failed: {ex}");
                vm.ShowErrorPopup(Strings.ErrorTitle, ex.Message);
            }
        }

        private void OnResetPrinterClicked(IViewManager vm)
        {
            var register = GetActiveRegisterOrAlert(vm);
            if (register == null)
                return;

            try
            {
                vm.ChangeProgressBarMessage(Strings.ProgressResettingPrinter);
                register.ExecuteResetPrinter();
                PluginContext.Operations.AddNotificationMessage(
                    Strings.ResetPrinterSuccessMessage,
                    Strings.DeviceFriendlyName,
                    TimeSpan.FromSeconds(8));
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Manual ResetPrinter failed: {ex}");
                vm.ShowErrorPopup(Strings.ErrorTitle, ex.Message);
            }
        }

        private EpsonCashRegister GetActiveRegisterOrAlert(IViewManager vm)
        {
            var register = registerRegistry.GetPrimaryRunning();
            if (register == null)
            {
                vm.ShowErrorPopup(Strings.ErrorTitle, Strings.DeviceNotStarted);
                return null;
            }

            return register;
        }

        private void DisposeRegistrations()
        {
            foreach (var reg in registrations)
            {
                try
                {
                    reg?.Dispose();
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

            registrations.Clear();
        }

        public void Dispose()
        {
            lock (syncRoot)
            {
                DisposeRegistrations();
            }
        }
    }
}
