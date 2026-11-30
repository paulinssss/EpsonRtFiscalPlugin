namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    /// <summary>
    /// Operational emission mode for commercial documents on Epson RT printers.
    /// </summary>
    internal enum ReceiptEmissionMode
    {
        /// <summary>
        /// Traditional full paper fiscal receipt on RT roll (no digital E-Receipt commands).
        /// </summary>
        PaperStandard = 0,

        /// <summary>
        /// 100% paperless fiscalization in DGFE via E-Receipt (Scontrinosmart). No paper printed.
        /// </summary>
        DigitalSmartOnly = 1,

        /// <summary>
        /// Paperless fiscalization in DGFE followed by a compact non-fiscal QR slip for the customer.
        /// </summary>
        DigitalSmartWithQrSlip = 2
    }
}
