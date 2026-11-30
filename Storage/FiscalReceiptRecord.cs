using System;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Storage
{
    /// <summary>
    /// Persisted fiscal quadruple returned by Epson RT upon issuing a commercial document.
    /// Used to support automatic lookup during full voids (annulli) and partial refunds (resi).
    /// </summary>
    internal sealed class FiscalReceiptRecord
    {
        public Guid OrderId { get; set; }

        public int OrderNumber { get; set; }

        public string SerialNumber { get; set; }

        public int ZRepNumber { get; set; }

        public int FiscalReceiptNumber { get; set; }

        public string ReceiptIsoDateTime { get; set; }

        public decimal FiscalReceiptAmount { get; set; }

        public string EmissionMode { get; set; }

        public string QrCodeUrl { get; set; }

        public DateTime SavedAtUtc { get; set; }

        public DateTime GetFiscalDateOrDefault()
        {
            if (!string.IsNullOrWhiteSpace(ReceiptIsoDateTime)
                && DateTime.TryParse(ReceiptIsoDateTime, out var parsed))
            {
                return parsed;
            }

            return SavedAtUtc == default ? DateTime.Now : SavedAtUtc.ToLocalTime();
        }
    }
}
