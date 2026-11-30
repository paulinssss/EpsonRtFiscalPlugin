using System.Collections.Generic;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    internal sealed class EpsonAddInfo
    {
        public int? FiscalReceiptNumber { get; set; }

        public int? ZRepNumber { get; set; }

        public decimal? FiscalReceiptAmount { get; set; }

        public string ReceiptIsoDateTime { get; set; }

        public string SerialNumber { get; set; }

        public string PrinterStatus { get; set; }

        public string ResponseCommand { get; set; }

        public string ResponseData { get; set; }

        public string RtType { get; set; }

        public string RtMainStatus { get; set; }

        public string RtSubStatus { get; set; }

        public bool? RtDailyOpen { get; set; }

        /// <summary>
        /// True when Epson RT reports rtNoWorkingPeriod="1" (Periodo Inattivo: Z-report required before issuing receipts).
        /// </summary>
        public bool? RtNoWorkingPeriod { get; set; }

        public string RtTrainingMode { get; set; }

        public Dictionary<string, string> RawFields { get; } = new Dictionary<string, string>();
    }

    internal sealed class EpsonResponse
    {
        public bool Success { get; set; }

        public string Code { get; set; }

        public string Status { get; set; }

        public EpsonAddInfo AddInfo { get; set; } = new EpsonAddInfo();

        public string RawXml { get; set; }

        /// <summary>
        /// True when a Smart E-Receipt (1132/1133) received Error 18 and fell back transparently to PaperStandard.
        /// </summary>
        public bool FallbackToPaperApplied { get; set; }
    }
}
