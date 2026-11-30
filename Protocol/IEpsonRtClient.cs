using System;
using System.Collections.Generic;
using Resto.Front.Api.EpsonRtFiscalPlugin.Configuration;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    /// <summary>
    /// Abstraction for communicating with an Epson RT fiscal printer via LAN (fpmate.cgi / ePOS-Print XML).
    /// </summary>
    internal interface IEpsonRtClient : IDisposable
    {
        void Configure(EpsonDeviceSettings settings);

        EpsonResponse ConnectAndQueryStatus();

        void Disconnect();

        EpsonResponse PrintFiscalReceipt(EpsonFiscalReceiptRequest request);

        EpsonResponse PrintFiscalVoid(EpsonFiscalRefundRequest request);

        EpsonResponse PrintFiscalRefund(EpsonFiscalRefundRequest request);

        EpsonResponse PrintNonFiscalDocument(IEnumerable<EpsonNonFiscalLine> lines);

        EpsonResponse PrintQrSlip(
            EpsonQrSlipRequest slip,
            string subtitleLine,
            string orderLine,
            string totalLine,
            string scanPromptLine,
            string nonFiscalDisclaimerLine);

        EpsonEReceiptStatusResult TryQueryEReceiptStatus(int zRepNumber, int docNumber, DateTime receiptDate);

        EpsonResponse PrintXReport(string displayLine1 = null, string displayLine2 = null);

        EpsonResponse PrintZReport(string displayLine1 = null, string displayLine2 = null);

        EpsonResponse OpenDrawer();

        EpsonResponse ResetPrinter();

        EpsonResponse QueryPrinterStatus();

        EpsonResponse QueryRtStatus();

        string TryGetSerialNumber(string rtTypeHint = null);

        void TryDisplayText(string line1, string line2);

        void TryClearDisplay();
    }
}
