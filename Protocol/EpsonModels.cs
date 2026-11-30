using System;
using System.Collections.Generic;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    internal enum FiscalRefundMode
    {
        FullVoid,
        PartialRefund
    }

    internal sealed class EpsonReceiptItem
    {
        public string Description { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public int Department { get; set; }

        public int Justification { get; set; } = 1;

        public decimal ItemDiscountAmount { get; set; }

        public string ItemDiscountDescription { get; set; }

        public decimal ItemSurchargeAmount { get; set; }

        public string ItemSurchargeDescription { get; set; }
    }

    internal sealed class EpsonSubtotalAdjustment
    {
        public string Description { get; set; }

        /// <summary>
        /// Epson adjustmentType: 1 = subtotal discount, 3 = subtotal surcharge.
        /// </summary>
        public int AdjustmentType { get; set; }

        public decimal Amount { get; set; }
    }

    internal sealed class EpsonPaymentItem
    {
        public string Description { get; set; }

        public decimal Amount { get; set; }

        /// <summary>
        /// Epson paymentType (0=Cash, 1=Check, 2=Card/Electronic, 3=Ticket, 4=MultipleTickets, 5=NotPaid, 6=MultiPurposeVoucher).
        /// </summary>
        public int PaymentType { get; set; }

        public int Index { get; set; }

        /// <summary>
        /// If true, sends payment="0.00" so the printer automatically settles the remaining balance.
        /// </summary>
        public bool SettleFullBalance { get; set; }
    }

    internal sealed class EpsonFiscalReceiptRequest
    {
        public int Operator { get; set; } = 1;

        public ReceiptEmissionMode EmissionMode { get; set; } = ReceiptEmissionMode.PaperStandard;

        public string CustomerEmail { get; set; }

        public string DisplayHeaderLine1 { get; set; }

        public string DisplayHeaderLine2 { get; set; }

        public List<string> HeaderMessages { get; } = new List<string>();

        public List<string> FooterMessages { get; } = new List<string>();

        public string LotteryCode { get; set; }

        public List<EpsonReceiptItem> Items { get; } = new List<EpsonReceiptItem>();

        public List<EpsonSubtotalAdjustment> SubtotalAdjustments { get; } = new List<EpsonSubtotalAdjustment>();

        public List<EpsonPaymentItem> Payments { get; } = new List<EpsonPaymentItem>();

        public bool OpenDrawer { get; set; }
    }

    internal sealed class EpsonRefundReference
    {
        public int ZRepNumber { get; set; }

        public int FiscalReceiptNumber { get; set; }

        public DateTime FiscalReceiptDate { get; set; }

        public string SerialNumber { get; set; }

        public FiscalRefundMode Mode { get; set; }
    }

    internal sealed class EpsonFiscalRefundRequest
    {
        public int Operator { get; set; } = 1;

        public EpsonRefundReference Reference { get; set; }

        public List<EpsonReceiptItem> Items { get; } = new List<EpsonReceiptItem>();

        public List<EpsonPaymentItem> Payments { get; } = new List<EpsonPaymentItem>();

        public bool OpenDrawer { get; set; }
    }

    internal sealed class EpsonNonFiscalLine
    {
        /// <summary>
        /// Epson font: 1=Normal, 2=Bold, 3=DoubleHeight, 4=Bold+DoubleHeight.
        /// </summary>
        public int Font { get; set; } = 1;

        public string Text { get; set; } = string.Empty;
    }

    internal sealed class EpsonQrSlipRequest
    {
        public int OrderNumber { get; set; }

        public string TableInfo { get; set; }

        public string OperatorName { get; set; }

        public string HeaderTitle { get; set; }

        public string SerialNumber { get; set; }

        public int ZRepNumber { get; set; }

        public int FiscalReceiptNumber { get; set; }

        public string ReceiptDateTimeDisplay { get; set; }

        public decimal TotalAmount { get; set; }

        public string QrCodeUrl { get; set; }

        public int QrCodeSize { get; set; } = 3;

        public int LineWidth { get; set; } = 48;
    }

    internal sealed class EpsonEReceiptStatusResult
    {
        public string Result { get; set; }

        public string ResultCode { get; set; }

        public string CustomerType { get; set; }

        public string Uuid { get; set; }

        public string Url { get; set; }

        public string FullDownloadUrl { get; set; }

        public bool IsReady => Result == "00" && !string.IsNullOrWhiteSpace(FullDownloadUrl);
    }
}
