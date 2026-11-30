using System;
using System.Collections.Generic;
using Resto.Front.Api.Attributes.JetBrains;
using Resto.Front.Api.Data.Device.Results;
using Resto.Front.Api.Data.Device.Settings;
using Resto.Front.Api.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Configuration;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Services;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Devices
{
    internal sealed class EpsonCashRegisterFactory : ICashRegisterFactory
    {
        public const string Code = "EpsonRtFiscalPrinter";

        private readonly ActiveRegisterRegistry registerRegistry;
        private readonly LotteryCodeStore lotteryStore;
        private readonly ReceiptEmissionOverrideStore emissionOverrideStore;

        public EpsonCashRegisterFactory(
            ActiveRegisterRegistry registerRegistry,
            LotteryCodeStore lotteryStore,
            ReceiptEmissionOverrideStore emissionOverrideStore)
        {
            this.registerRegistry = registerRegistry ?? throw new ArgumentNullException(nameof(registerRegistry));
            this.lotteryStore = lotteryStore ?? throw new ArgumentNullException(nameof(lotteryStore));
            this.emissionOverrideStore = emissionOverrideStore ?? throw new ArgumentNullException(nameof(emissionOverrideStore));
            DefaultDeviceSettings = CreateDefaultDeviceSettings();
        }

        [NotNull]
        public string FactoryCode => Code;

        [NotNull]
        public string Description => Strings.FactoryDescription;

        [NotNull]
        public DeviceSettings DefaultDeviceSettings { get; }

        public ICashRegister Create(Guid deviceId, [NotNull] CashRegisterSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            var register = new EpsonCashRegister(deviceId, settings, registerRegistry, lotteryStore, emissionOverrideStore);
            registerRegistry.Register(register);
            return register;
        }

        private static CashRegisterSettings CreateDefaultDeviceSettings()
        {
            return new CashRegisterSettings
            {
                FactoryCode = Code,
                FriendlyName = Strings.DeviceFriendlyName,
                Description = Strings.FactoryDescription,
                Autorun = true,
                Settings = EpsonDeviceSettings.CreateDefaultSettings(),
                Font0Width = new DeviceNumberSetting
                {
                    Name = "Font0Width",
                    Label = Strings.SettingFontWidthLabel,
                    Value = 48,
                    MinValue = 20,
                    MaxValue = 80,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                // PaymentType:Index mapping aligned with Epson RT specification (Section 2.2)
                FiscalRegisterPaymentTypes = new List<FiscalRegisterPaymentType>
                {
                    new FiscalRegisterPaymentType { Id = "0:0", Name = Strings.PaymentCash },
                    new FiscalRegisterPaymentType { Id = "1:0", Name = Strings.PaymentCheck },
                    new FiscalRegisterPaymentType { Id = "2:1", Name = Strings.PaymentDebitCard },
                    new FiscalRegisterPaymentType { Id = "2:2", Name = Strings.PaymentCreditCard },
                    new FiscalRegisterPaymentType { Id = "2:3", Name = Strings.PaymentDigitalApp },
                    new FiscalRegisterPaymentType { Id = "3:1", Name = Strings.PaymentTicket },
                    new FiscalRegisterPaymentType { Id = "4:1", Name = Strings.PaymentMultipleTickets },
                    new FiscalRegisterPaymentType { Id = "5:0", Name = Strings.PaymentNotPaid },
                    new FiscalRegisterPaymentType { Id = "5:3", Name = Strings.PaymentNotPaidInvoice },
                    new FiscalRegisterPaymentType { Id = "6:1", Name = Strings.PaymentMultiPurposeVoucher }
                },
                // VAT -> Epson RT department (1..99) mapping aligned with Section 2.1
                FiscalRegisterTaxItems = new List<FiscalRegisterTaxItem>
                {
                    new FiscalRegisterTaxItem("1", false, true, 22m, "IVA 22% (Rep. 1)"),
                    new FiscalRegisterTaxItem("2", false, true, 10m, "IVA 10% (Rep. 2)"),
                    new FiscalRegisterTaxItem("3", false, true, 5m, "IVA 5% (Rep. 3)"),
                    new FiscalRegisterTaxItem("4", false, true, 4m, "IVA 4% (Rep. 4)"),
                    new FiscalRegisterTaxItem("10", false, false, 0m, "Esente N4 (Rep. 10)"),
                    new FiscalRegisterTaxItem("11", false, false, 0m, "Non Sogg. N2 (Rep. 11)"),
                    new FiscalRegisterTaxItem("12", false, false, 0m, "Non Imp. N3 (Rep. 12)")
                }
            };
        }
    }
}
