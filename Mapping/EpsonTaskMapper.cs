using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Resto.Front.Api.Data.Device.Results;
using Resto.Front.Api.Data.Device.Settings;
using Resto.Front.Api.Data.Device.Tasks;
using Resto.Front.Api.EpsonRtFiscalPlugin.Configuration;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;
using Resto.Front.Api.Exceptions;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Mapping
{
    /// <summary>
    /// Maps SyrveFront ChequeTask items, VAT departments, discounts/surcharges, payments and lottery code
    /// into Epson RT XML request models.
    /// </summary>
    internal sealed class EpsonTaskMapper
    {
        private static readonly Regex LotteryCodeRegex = new Regex("^[A-Z0-9]{8}$", RegexOptions.Compiled);

        private readonly CashRegisterSettings cashRegisterSettings;
        private readonly EpsonDeviceSettings typedSettings;

        public EpsonTaskMapper(CashRegisterSettings cashRegisterSettings, EpsonDeviceSettings typedSettings)
        {
            this.cashRegisterSettings = cashRegisterSettings ?? throw new ArgumentNullException(nameof(cashRegisterSettings));
            this.typedSettings = typedSettings ?? throw new ArgumentNullException(nameof(typedSettings));
        }

        public EpsonFiscalReceiptRequest MapFiscalReceipt(ChequeTask chequeTask, string externalLotteryCode)
        {
            if (chequeTask == null)
                throw new ArgumentNullException(nameof(chequeTask));

            var request = new EpsonFiscalReceiptRequest
            {
                Operator = typedSettings.DefaultOperator,
                LotteryCode = ResolveLotteryCode(externalLotteryCode, chequeTask.AdditionalChequeAttribute)
            };

            if (chequeTask.TextBeforeCheque?.Markup != null)
            {
                var headerLines = SyrveMarkupParser.Parse(chequeTask.TextBeforeCheque.Markup, typedSettings.Font0Width);
                foreach (var line in headerLines.Where(l => !string.IsNullOrWhiteSpace(l.Text)))
                    request.HeaderMessages.Add(line.Text.Trim());
            }

            if (chequeTask.TextAfterCheque?.Markup != null)
            {
                var footerLines = SyrveMarkupParser.Parse(chequeTask.TextAfterCheque.Markup, typedSettings.Font0Width);
                foreach (var line in footerLines.Where(l => !string.IsNullOrWhiteSpace(l.Text)))
                    request.FooterMessages.Add(line.Text.Trim());
            }

            decimal runningItemsNet = 0m;

            if (chequeTask.Sales != null)
            {
                foreach (var sale in chequeTask.Sales)
                {
                    var mapped = MapSaleItem(sale);
                    request.Items.Add(mapped);
                    runningItemsNet += decimal.Round(mapped.Quantity * mapped.UnitPrice, 2, MidpointRounding.AwayFromZero)
                                       - mapped.ItemDiscountAmount
                                       + mapped.ItemSurchargeAmount;
                }
            }

            // Reconcile document-level discounts, increases or rounding against Syrve's ResultSum
            var targetTotal = Math.Abs(chequeTask.ResultSum);
            var delta = decimal.Round(runningItemsNet - targetTotal, 2, MidpointRounding.AwayFromZero);

            if (delta > 0.00m)
            {
                request.SubtotalAdjustments.Add(new EpsonSubtotalAdjustment
                {
                    Description = Strings.ReceiptSubtotalDiscount,
                    AdjustmentType = 1, // subtotal discount
                    Amount = delta
                });
            }
            else if (delta < 0.00m)
            {
                request.SubtotalAdjustments.Add(new EpsonSubtotalAdjustment
                {
                    Description = Strings.ReceiptSubtotalSurcharge,
                    AdjustmentType = 3, // subtotal surcharge
                    Amount = Math.Abs(delta)
                });
            }

            var payments = MapPayments(chequeTask, targetTotal, out var hasCashPayment);
            foreach (var p in payments)
                request.Payments.Add(p);

            request.OpenDrawer = typedSettings.OpenDrawerOnCash && hasCashPayment;

            return request;
        }

        public EpsonFiscalRefundRequest MapFiscalRefund(ChequeTask chequeTask, EpsonRefundReference reference)
        {
            if (chequeTask == null)
                throw new ArgumentNullException(nameof(chequeTask));
            if (reference == null)
                throw new ArgumentNullException(nameof(reference));

            var request = new EpsonFiscalRefundRequest
            {
                Operator = typedSettings.DefaultOperator,
                Reference = reference
            };

            if (chequeTask.Sales != null)
            {
                foreach (var sale in chequeTask.Sales)
                {
                    request.Items.Add(MapSaleItem(sale, useNetUnitPrice: true));
                }
            }

            var targetTotal = Math.Abs(chequeTask.ResultSum);
            var payments = MapPayments(chequeTask, targetTotal, out var hasCashPayment);
            foreach (var p in payments)
                request.Payments.Add(p);

            request.OpenDrawer = typedSettings.OpenDrawerOnCash && hasCashPayment;

            return request;
        }

        public List<CashRegisterVatData> BuildVatTotalizers(ChequeTask chequeTask)
        {
            var vatTotalizers = new List<CashRegisterVatData>();
            if (chequeTask?.Sales == null)
                return vatTotalizers;

            foreach (var sale in chequeTask.Sales)
            {
                var rate = sale.Vat.GetValueOrDefault();
                var vatItem = vatTotalizers.FirstOrDefault(item =>
                    (!string.IsNullOrEmpty(sale.TaxId) && item.TaxId == sale.TaxId)
                    || (item.IsTaxable == sale.IsTaxable && item.TaxPercent == rate));

                if (vatItem == null)
                {
                    vatItem = new CashRegisterVatData(
                        sale.TaxId ?? ResolveDepartment(sale).ToString(CultureInfo.InvariantCulture),
                        sale.IsTaxable,
                        true,
                        rate,
                        $"IVA {rate:0.##}%");
                    vatTotalizers.Add(vatItem);
                }

                var lineSum = Math.Abs(sale.Sum.GetValueOrDefault());
                if (rate > 0m)
                {
                    vatItem.TaxAmount += decimal.Round(rate * lineSum / (100m + rate), 2, MidpointRounding.AwayFromZero);
                }
                vatItem.HaveTaxAmount = true;
            }

            return vatTotalizers;
        }

        public int ResolveDepartment(ChequeSale sale)
        {
            if (sale == null)
                return typedSettings.DefaultDepartment;

            // 1. Direct department ID in TaxId (BackOffice FiscalRegisterTaxItems.Id)
            if (TryParseDepartment(sale.TaxId, out var directDept))
                return directDept;

            // 2. Match by VAT percent in configured FiscalRegisterTaxItems
            var taxItems = cashRegisterSettings.FiscalRegisterTaxItems;
            if (taxItems != null && taxItems.Count > 0)
            {
                var rate = sale.Vat.GetValueOrDefault();
                var matched = taxItems.FirstOrDefault(t =>
                    t.IsTaxable == sale.IsTaxable && t.TaxPercent == rate)
                    ?? taxItems.FirstOrDefault(t => t.TaxPercent == rate);

                if (matched != null && TryParseDepartment(matched.TaxId, out var matchedDept))
                    return matchedDept;
            }

            throw new DeviceException(string.Format(
                Strings.ErrorUnmappedVatFormat,
                sale.Name ?? string.Empty,
                sale.TaxId ?? "-",
                sale.Vat.GetValueOrDefault()));
        }

        public static bool TryParsePaymentMapping(string paymentRegisterId, out int paymentType, out int index)
        {
            paymentType = 0;
            index = 0;

            if (string.IsNullOrWhiteSpace(paymentRegisterId))
                return false;

            var parts = paymentRegisterId.Trim().Split(new[] { ':', ';', '-', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return false;

            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out paymentType))
                return false;

            if (paymentType < 0 || paymentType > 6)
                return false;

            if (parts.Length > 1)
            {
                if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out index) || index < 0)
                    index = 0;
            }

            return true;
        }

        public static string NormalizeAndValidateLotteryCode(string rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
                return null;

            var normalized = rawCode.Trim().ToUpperInvariant();
            return LotteryCodeRegex.IsMatch(normalized) ? normalized : null;
        }

        private EpsonReceiptItem MapSaleItem(ChequeSale sale, bool useNetUnitPrice = false)
        {
            var qty = Math.Abs(sale.Amount.GetValueOrDefault(1m));
            if (qty < 0.001m)
                qty = 1m;

            var grossPrice = Math.Abs(sale.Price.GetValueOrDefault());
            var lineSum = Math.Abs(sale.Sum.GetValueOrDefault(decimal.Round(qty * grossPrice, 2, MidpointRounding.AwayFromZero)));
            var dept = ResolveDepartment(sale);

            if (useNetUnitPrice)
            {
                var netUnit = qty > 0m ? decimal.Round(lineSum / qty, 2, MidpointRounding.AwayFromZero) : lineSum;
                return new EpsonReceiptItem
                {
                    Description = string.IsNullOrWhiteSpace(sale.Name) ? "Articolo" : sale.Name,
                    Quantity = qty,
                    UnitPrice = netUnit,
                    Department = dept,
                    Justification = 1
                };
            }

            var grossLineTotal = decimal.Round(qty * grossPrice, 2, MidpointRounding.AwayFromZero);
            decimal discountAmt = 0m;
            decimal surchargeAmt = 0m;

            if (grossLineTotal > lineSum)
                discountAmt = decimal.Round(grossLineTotal - lineSum, 2, MidpointRounding.AwayFromZero);
            else if (lineSum > grossLineTotal)
                surchargeAmt = decimal.Round(lineSum - grossLineTotal, 2, MidpointRounding.AwayFromZero);

            return new EpsonReceiptItem
            {
                Description = string.IsNullOrWhiteSpace(sale.Name) ? "Articolo" : sale.Name,
                Quantity = qty,
                UnitPrice = grossPrice,
                Department = dept,
                Justification = 1,
                ItemDiscountAmount = discountAmt,
                ItemDiscountDescription = Strings.ReceiptItemDiscount,
                ItemSurchargeAmount = surchargeAmt,
                ItemSurchargeDescription = Strings.ReceiptItemSurcharge
            };
        }

        private List<EpsonPaymentItem> MapPayments(ChequeTask chequeTask, decimal totalDue, out bool hasCashPayment)
        {
            var nonCash = new List<EpsonPaymentItem>();
            var cash = new List<EpsonPaymentItem>();

            if (chequeTask.CardPayments != null)
            {
                foreach (var cp in chequeTask.CardPayments.Where(p => p != null && Math.Abs(p.Sum) > 0m))
                {
                    if (!TryParsePaymentMapping(cp.PaymentRegisterId, out var payType, out var idx))
                    {
                        payType = 2; // default electronic payment
                        idx = 1;
                    }

                    var item = new EpsonPaymentItem
                    {
                        Description = string.IsNullOrWhiteSpace(cp.Name) ? Strings.PaymentCard : cp.Name,
                        Amount = Math.Abs(cp.Sum),
                        PaymentType = payType,
                        Index = idx
                    };

                    if (payType == 0)
                        cash.Add(item);
                    else
                        nonCash.Add(item);
                }
            }

            if (chequeTask.CashPayments != null && chequeTask.CashPayments.Count > 0)
            {
                foreach (var cp in chequeTask.CashPayments.Where(p => p != null && Math.Abs(p.Sum) > 0m))
                {
                    if (!TryParsePaymentMapping(cp.PaymentRegisterId, out var payType, out var idx))
                    {
                        payType = 0;
                        idx = 0;
                    }

                    cash.Add(new EpsonPaymentItem
                    {
                        Description = string.IsNullOrWhiteSpace(cp.Name) ? Strings.PaymentCash : cp.Name,
                        Amount = Math.Abs(cp.Sum),
                        PaymentType = payType,
                        Index = idx
                    });
                }
            }
            else if (Math.Abs(chequeTask.CashPayment) > 0m)
            {
                cash.Add(new EpsonPaymentItem
                {
                    Description = Strings.PaymentCash,
                    Amount = Math.Abs(chequeTask.CashPayment),
                    PaymentType = 0,
                    Index = 0
                });
            }

            hasCashPayment = cash.Count > 0;

            // Always send non-cash payments first so any cash change ("RESTO") applies legally only to paymentType=0.
            var ordered = new List<EpsonPaymentItem>(nonCash.Count + cash.Count);
            ordered.AddRange(nonCash);
            ordered.AddRange(cash);

            if (ordered.Count == 0)
            {
                ordered.Add(new EpsonPaymentItem
                {
                    Description = Strings.PaymentCash,
                    Amount = totalDue,
                    PaymentType = 0,
                    Index = 0,
                    SettleFullBalance = true
                });
                hasCashPayment = true;
                return ordered;
            }

            if (ordered.Count == 1)
            {
                var single = ordered[0];
                // For electronic payments (paymentType=2), never exceed remaining balance (Error 21).
                // For single non-cash or exact cash payment, use payment="0.00" (SettleFullBalance).
                if (single.PaymentType != 0 || single.Amount <= totalDue)
                {
                    single.SettleFullBalance = true;
                }
                return ordered;
            }

            // Multiple payments: clamp electronic payments so they never exceed remaining balance.
            decimal remaining = totalDue;
            for (int i = 0; i < ordered.Count; i++)
            {
                var p = ordered[i];
                if (p.PaymentType == 2 && p.Amount > remaining)
                {
                    p.Amount = Math.Max(0m, remaining);
                }

                remaining = Math.Max(0m, remaining - p.Amount);
            }

            return ordered;
        }

        private static string ResolveLotteryCode(string externalLotteryCode, string additionalChequeAttribute)
        {
            var fromStore = NormalizeAndValidateLotteryCode(externalLotteryCode);
            if (!string.IsNullOrEmpty(fromStore))
                return fromStore;

            return NormalizeAndValidateLotteryCode(additionalChequeAttribute);
        }

        private static bool TryParseDepartment(string taxId, out int department)
        {
            department = 0;
            if (string.IsNullOrWhiteSpace(taxId))
                return false;

            if (int.TryParse(taxId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out department))
                return department >= 1 && department <= 99;

            return false;
        }
    }
}
