using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting;
using Resto.Front.Api.Attributes;
using Resto.Front.Api.Attributes.JetBrains;
using Resto.Front.Api.EpsonRtFiscalPlugin.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Services;
using Resto.Front.Api.EpsonRtFiscalPlugin.UI;
using Resto.Front.Api.Exceptions;

namespace Resto.Front.Api.EpsonRtFiscalPlugin
{
    [UsedImplicitly]
    [PluginLicenseModuleId(21112901)]
    public sealed class EpsonRtFiscalPlugin : IFrontPlugin
    {
        private readonly Stack<IDisposable> subscriptions = new Stack<IDisposable>();
        private readonly PluginsMenuManager pluginsMenuManager;
        private readonly LotteryPaymentButtonManager lotteryButtonManager;
        private readonly SmartReceiptPaymentButtonManager smartReceiptButtonManager;

        public EpsonRtFiscalPlugin()
        {
            var assemblyName = Assembly.GetExecutingAssembly().GetName();
#if SYRVE_API_V9
            const string apiVersion = "V9";
#else
            const string apiVersion = "V8";
#endif
            PluginContext.Log.Info($"Initializing {assemblyName.Name} v{assemblyName.Version} (API {apiVersion})...");

            try
            {
                ApplyHostCulture();

                var registerRegistry = new ActiveRegisterRegistry();
                var lotteryStore = new LotteryCodeStore();
                var emissionOverrideStore = new ReceiptEmissionOverrideStore();

                var cashRegisterFactory = new EpsonCashRegisterFactory(registerRegistry, lotteryStore, emissionOverrideStore);
                subscriptions.Push(PluginContext.Operations.RegisterCashRegisterFactory(cashRegisterFactory));

                var displayMonitor = new OrderDisplayMonitor(registerRegistry);
                subscriptions.Push(displayMonitor);

                lotteryButtonManager = new LotteryPaymentButtonManager(lotteryStore);
                subscriptions.Push(lotteryButtonManager);

                smartReceiptButtonManager = new SmartReceiptPaymentButtonManager(registerRegistry, emissionOverrideStore);
                subscriptions.Push(smartReceiptButtonManager);

                pluginsMenuManager = new PluginsMenuManager(registerRegistry);
                subscriptions.Push(pluginsMenuManager);

                subscriptions.Push(
                    PluginContext.Notifications.CurrentCultureChanged.Subscribe(xc =>
                    {
                        ApplyCulture(xc.culture, xc.uiCulture);
                        lotteryButtonManager.RefreshLanguage();
                        smartReceiptButtonManager.RefreshLanguage();
                        pluginsMenuManager.RefreshLabels();
                    }));

                PluginContext.Log.Info(
                    $"EpsonRtFiscalPlugin v{assemblyName.Version} (API {apiVersion}) started. Registered cash register factory '{cashRegisterFactory.FactoryCode}'.");
            }
            catch (LicenseRestrictionException ex)
            {
                PluginContext.Log.Warn($"EpsonRtFiscalPlugin license restriction: {ex.Message}");
                Dispose();
                PluginContext.Shutdown();
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"EpsonRtFiscalPlugin failed to start: {ex}");
                Dispose();
                PluginContext.Shutdown();
            }
        }

        private static void ApplyHostCulture()
        {
            try
            {
                var settings = PluginContext.Operations.GetHostTerminalSettings();
                ApplyCulture(settings.Culture, settings.UICulture);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"EpsonRtFiscalPlugin: could not read host terminal culture: {ex.Message}");
            }
        }

        private static void ApplyCulture(CultureInfo culture, CultureInfo uiCulture)
        {
            if (culture != null)
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.DefaultThreadCurrentCulture = culture;
            }

            if (uiCulture != null)
            {
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.DefaultThreadCurrentUICulture = uiCulture;
                Strings.SetCulture(uiCulture);
            }
            else if (culture != null)
            {
                Strings.SetCulture(culture);
            }
        }

        public void Dispose()
        {
            while (subscriptions.Any())
            {
                var subscription = subscriptions.Pop();
                try
                {
                    subscription.Dispose();
                }
                catch (RemotingException)
                {
                    // Host connection already closed
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"EpsonRtFiscalPlugin: error disposing resource: {ex.Message}");
                }
            }

            PluginContext.Log.Info("EpsonRtFiscalPlugin stopped.");
        }
    }
}
