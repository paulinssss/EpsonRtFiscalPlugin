using System;
using System.Collections.Generic;
using System.Linq;
using Resto.Front.Api.Data.Device.Settings;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Configuration
{
    /// <summary>
    /// Strongly-typed wrapper over SyrveFront <see cref="CashRegisterSettings"/> for Epson RT fiscal printers.
    /// </summary>
    internal sealed class EpsonDeviceSettings
    {
        public const string HostSettingName = "EpsonHost";
        public const string PortSettingName = "EpsonPort";
        public const string FiscalSerialNumberSettingName = "EpsonFiscalSerialNumber";
        public const string ReceiptEmissionModeSettingName = "EpsonReceiptEmissionMode";
        public const string SmartReceiptBaseUrlSettingName = "EpsonSmartReceiptBaseUrl";
        public const string QrCodeSizeSettingName = "EpsonQrCodeSize";
        public const string QrSlipHeaderSettingName = "EpsonQrSlipHeader";
        public const string UseHttpsSettingName = "EpsonUseHttps";
        public const string IgnoreSslErrorsSettingName = "EpsonIgnoreSslErrors";
        public const string TimeoutMsSettingName = "EpsonTimeoutMs";
        public const string DefaultOperatorSettingName = "EpsonDefaultOperator";
        public const string DefaultDepartmentSettingName = "EpsonDefaultDepartment";
        public const string OpenDrawerOnCashSettingName = "EpsonOpenDrawerOnCash";
        public const string UseNdcRefundModeSettingName = "EpsonUseNdcRefundMode";
        public const string EnableLiveOrderDisplaySettingName = "EpsonEnableLiveOrderDisplay";
        public const string AutoResetOnDirtyStateSettingName = "EpsonAutoResetOnDirtyState";
        public const string LogXmlTrafficSettingName = "EpsonLogXmlTraffic";

        private readonly CashRegisterSettings settings;

        public EpsonDeviceSettings(CashRegisterSettings settings)
        {
            this.settings = settings;
        }

        public string Host => GetSetting<DeviceStringSetting>(HostSettingName)?.Value ?? "192.168.1.100";

        public int Port => (int)(GetSetting<DeviceNumberSetting>(PortSettingName)?.Value ?? 80);

        public string FiscalSerialNumber => (GetSetting<DeviceStringSetting>(FiscalSerialNumberSettingName)?.Value ?? string.Empty).Trim().ToUpperInvariant();

        public ReceiptEmissionMode ReceiptEmissionMode
        {
            get
            {
                var enumSetting = GetSetting<DeviceCustomEnumSetting>(ReceiptEmissionModeSettingName);
                var selected = enumSetting?.Values?.FirstOrDefault(v => v.IsDefault)?.Name;
                if (Enum.TryParse<ReceiptEmissionMode>(selected, true, out var parsed))
                    return parsed;
                return ReceiptEmissionMode.PaperStandard;
            }
        }

        public string SmartReceiptBaseUrl => (GetSetting<DeviceStringSetting>(SmartReceiptBaseUrlSettingName)?.Value ?? string.Empty).Trim();

        public int QrCodeSize
        {
            get
            {
                var size = (int)(GetSetting<DeviceNumberSetting>(QrCodeSizeSettingName)?.Value ?? 3);
                return Math.Max(2, Math.Min(8, size));
            }
        }

        public string QrSlipHeader
        {
            get
            {
                var val = GetSetting<DeviceStringSetting>(QrSlipHeaderSettingName)?.Value;
                return string.IsNullOrWhiteSpace(val) ? Strings.QrSlipDefaultHeader : val.Trim();
            }
        }

        public bool UseHttps => GetSetting<DeviceBooleanSetting>(UseHttpsSettingName)?.Value ?? false;

        public bool IgnoreSslErrors => GetSetting<DeviceBooleanSetting>(IgnoreSslErrorsSettingName)?.Value ?? true;

        public int TimeoutMs => (int)(GetSetting<DeviceNumberSetting>(TimeoutMsSettingName)?.Value ?? 10000);

        public int DefaultOperator => (int)(GetSetting<DeviceNumberSetting>(DefaultOperatorSettingName)?.Value ?? 1);

        public int DefaultDepartment => (int)(GetSetting<DeviceNumberSetting>(DefaultDepartmentSettingName)?.Value ?? 1);

        public bool OpenDrawerOnCash => GetSetting<DeviceBooleanSetting>(OpenDrawerOnCashSettingName)?.Value ?? true;

        public bool UseNdcRefundMode => GetSetting<DeviceBooleanSetting>(UseNdcRefundModeSettingName)?.Value ?? true;

        public bool EnableLiveOrderDisplay => GetSetting<DeviceBooleanSetting>(EnableLiveOrderDisplaySettingName)?.Value ?? true;

        public bool AutoResetOnDirtyState => GetSetting<DeviceBooleanSetting>(AutoResetOnDirtyStateSettingName)?.Value ?? false;

        public bool LogXmlTraffic => GetSetting<DeviceBooleanSetting>(LogXmlTrafficSettingName)?.Value ?? false;

        public int Font0Width => (int)(settings?.Font0Width?.Value ?? 48);

        private T GetSetting<T>(string name) where T : DeviceSetting
        {
            return settings?.Settings?.FirstOrDefault(s => s.Name == name) as T;
        }

        public static List<DeviceSetting> CreateDefaultSettings()
        {
            return new List<DeviceSetting>
            {
                new DeviceStringSetting
                {
                    Name = HostSettingName,
                    Label = Strings.SettingHostLabel,
                    Value = "192.168.1.100",
                    MaxLength = 255
                },
                new DeviceNumberSetting
                {
                    Name = PortSettingName,
                    Label = Strings.SettingPortLabel,
                    Value = 80,
                    MinValue = 1,
                    MaxValue = 65535,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                new DeviceStringSetting
                {
                    Name = FiscalSerialNumberSettingName,
                    Label = Strings.SettingSerialNumberLabel,
                    Value = string.Empty,
                    MaxLength = 11
                },
                new DeviceCustomEnumSetting
                {
                    Name = ReceiptEmissionModeSettingName,
                    Label = Strings.SettingEmissionModeLabel,
                    IsList = true,
                    Values = new List<DeviceCustomEnumSettingValue>
                    {
                        new DeviceCustomEnumSettingValue
                        {
                            Name = nameof(ReceiptEmissionMode.PaperStandard),
                            IsDefault = true,
                            Label = Strings.EmissionModePaperLabel
                        },
                        new DeviceCustomEnumSettingValue
                        {
                            Name = nameof(ReceiptEmissionMode.DigitalSmartOnly),
                            IsDefault = false,
                            Label = Strings.EmissionModeDigitalOnlyLabel
                        },
                        new DeviceCustomEnumSettingValue
                        {
                            Name = nameof(ReceiptEmissionMode.DigitalSmartWithQrSlip),
                            IsDefault = false,
                            Label = Strings.EmissionModeSmartQrLabel
                        }
                    }
                },
                new DeviceStringSetting
                {
                    Name = SmartReceiptBaseUrlSettingName,
                    Label = Strings.SettingSmartBaseUrlLabel,
                    Value = string.Empty,
                    MaxLength = 255
                },
                new DeviceNumberSetting
                {
                    Name = QrCodeSizeSettingName,
                    Label = Strings.SettingQrCodeSizeLabel,
                    Value = 3,
                    MinValue = 2,
                    MaxValue = 8,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                new DeviceStringSetting
                {
                    Name = QrSlipHeaderSettingName,
                    Label = Strings.SettingQrSlipHeaderLabel,
                    Value = Strings.QrSlipDefaultHeader,
                    MaxLength = 46
                },
                new DeviceBooleanSetting
                {
                    Name = UseHttpsSettingName,
                    Label = Strings.SettingUseHttpsLabel,
                    Value = false
                },
                new DeviceBooleanSetting
                {
                    Name = IgnoreSslErrorsSettingName,
                    Label = Strings.SettingIgnoreSslLabel,
                    Value = true
                },
                new DeviceNumberSetting
                {
                    Name = TimeoutMsSettingName,
                    Label = Strings.SettingTimeoutLabel,
                    Value = 10000,
                    MinValue = 1000,
                    MaxValue = 60000,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                new DeviceNumberSetting
                {
                    Name = DefaultOperatorSettingName,
                    Label = Strings.SettingOperatorLabel,
                    Value = 1,
                    MinValue = 1,
                    MaxValue = 99,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                new DeviceNumberSetting
                {
                    Name = DefaultDepartmentSettingName,
                    Label = Strings.SettingDefaultDepartmentLabel,
                    Value = 1,
                    MinValue = 1,
                    MaxValue = 99,
                    SettingKind = DeviceNumberSettingKind.Integer
                },
                new DeviceBooleanSetting
                {
                    Name = OpenDrawerOnCashSettingName,
                    Label = Strings.SettingOpenDrawerOnCashLabel,
                    Value = true
                },
                new DeviceBooleanSetting
                {
                    Name = UseNdcRefundModeSettingName,
                    Label = Strings.SettingUseNdcRefundModeLabel,
                    Value = true
                },
                new DeviceBooleanSetting
                {
                    Name = EnableLiveOrderDisplaySettingName,
                    Label = Strings.SettingEnableLiveOrderDisplayLabel,
                    Value = true
                },
                new DeviceBooleanSetting
                {
                    Name = AutoResetOnDirtyStateSettingName,
                    Label = Strings.SettingAutoResetLabel,
                    Value = false
                },
                new DeviceBooleanSetting
                {
                    Name = LogXmlTrafficSettingName,
                    Label = Strings.SettingLogXmlLabel,
                    Value = false
                }
            };
        }
    }
}
