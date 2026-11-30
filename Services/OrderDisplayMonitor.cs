using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.Remoting;
using System.Threading.Tasks;
using Resto.Front.Api.Data.Common;
using Resto.Front.Api.Data.Orders;
using Resto.Front.Api.EpsonRtFiscalPlugin.Devices;
using Resto.Front.Api.EpsonRtFiscalPlugin.Localization;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Services
{
    /// <summary>
    /// Subscribes to SyrveFront OrderChanged and ScreenChanged streams to push live updates
    /// (added items, guests/customers, discounts, order total) to the Epson RT customer display.
    /// </summary>
    internal sealed class OrderDisplayMonitor : IDisposable
    {
        private readonly ActiveRegisterRegistry registerRegistry;
        private readonly ConcurrentDictionary<Guid, OrderDisplaySnapshot> snapshots =
            new ConcurrentDictionary<Guid, OrderDisplaySnapshot>();
        private readonly Subject<(string line1, string line2, bool clear)> displayQueue =
            new Subject<(string line1, string line2, bool clear)>();

        private IDisposable orderSubscription;
        private IDisposable screenSubscription;
        private IDisposable queueSubscription;
        private bool disposed;

        public OrderDisplayMonitor(ActiveRegisterRegistry registerRegistry)
        {
            this.registerRegistry = registerRegistry ?? throw new ArgumentNullException(nameof(registerRegistry));

            queueSubscription = displayQueue
                .Throttle(TimeSpan.FromMilliseconds(150))
                .Subscribe(msg => Task.Run(() => DispatchToDisplay(msg.line1, msg.line2, msg.clear)));

            orderSubscription = PluginContext.Notifications.OrderChanged
                .Where(e => e.Entity != null)
                .Subscribe(e => OnOrderChanged(e.EventType, e.Entity));

            screenSubscription = PluginContext.Notifications.ScreenChanged
                .Subscribe(OnScreenChanged);
        }

        private void OnOrderChanged(EntityEventType eventType, IOrder order)
        {
            if (disposed || order == null)
                return;

            try
            {
                var register = registerRegistry.GetPrimaryRunning();
                if (register == null || !register.IsLiveOrderDisplayEnabled)
                    return;

                if (eventType == EntityEventType.Removed || order.Status == OrderStatus.Closed || order.Status == OrderStatus.Deleted)
                {
                    snapshots.TryRemove(order.Id, out _);
                    displayQueue.OnNext((Strings.DisplayGoodbyeLine1, Strings.DisplayGoodbyeLine2, false));
                    return;
                }

                var activeItems = order.Items?
                    .OfType<IOrderProductItem>()
                    .Where(i => !i.Deleted)
                    .ToList();

                var itemCount = activeItems?.Count ?? 0;
                var discountCount = order.Discounts?.Count ?? 0;
                var customerCount = order.CustomerIds?.Count ?? 0;
                var guestCount = order.Guests?.Count ?? 0;
                var total = order.ResultSum;

                snapshots.TryGetValue(order.Id, out var prev);

                string line1;
                string line2 = FormatTotalLine(total);

                if (prev != null && discountCount > prev.DiscountCount && order.Discounts != null && order.Discounts.Count > 0)
                {
                    var lastDiscount = order.Discounts.Last();
                    line1 = lastDiscount?.DiscountType?.Name ?? Strings.ReceiptSubtotalDiscount;
                }
                else if (prev != null && (customerCount > prev.CustomerCount || guestCount > prev.GuestCount))
                {
                    var guestName = order.Guests?.LastOrDefault()?.Name;
                    line1 = !string.IsNullOrWhiteSpace(guestName)
                        ? guestName
                        : Strings.DisplayCustomerAdded;
                }
                else if (activeItems != null && activeItems.Count > 0)
                {
                    var lastItem = activeItems.Last();
                    var itemName = lastItem.Product?.Name ?? string.Empty;
                    line1 = itemName;
                    line2 = FormatItemAndTotalLine(lastItem.Amount, lastItem.ResultSum, total);
                }
                else
                {
                    line1 = Strings.DisplayWelcomeLine1;
                    line2 = FormatTotalLine(total);
                }

                snapshots[order.Id] = new OrderDisplaySnapshot
                {
                    ItemCount = itemCount,
                    DiscountCount = discountCount,
                    CustomerCount = customerCount,
                    GuestCount = guestCount,
                    Total = total
                };

                displayQueue.OnNext((line1, line2, false));
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"OrderDisplayMonitor: error processing OrderChanged: {ex.Message}");
            }
        }

        private void OnScreenChanged(Resto.Front.Api.Data.Screens.IScreen screen)
        {
            if (disposed || screen == null)
                return;

            try
            {
                var register = registerRegistry.GetPrimaryRunning();
                if (register == null || !register.IsLiveOrderDisplayEnabled)
                    return;

                var typeName = screen.GetType().Name;
                if (typeName.IndexOf("OrderEdit", StringComparison.OrdinalIgnoreCase) < 0
                    && typeName.IndexOf("Payment", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    displayQueue.OnNext((Strings.DisplayWelcomeLine1, Strings.DisplayWelcomeLine2, false));
                }
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"OrderDisplayMonitor: error processing ScreenChanged: {ex.Message}");
            }
        }

        private void DispatchToDisplay(string line1, string line2, bool clear)
        {
            if (disposed)
                return;

            try
            {
                var register = registerRegistry.GetPrimaryRunning();
                if (register == null || !register.IsLiveOrderDisplayEnabled)
                    return;

                if (clear)
                    register.SendClearDisplayBestEffort();
                else
                    register.SendDisplayTextBestEffort(line1, line2);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"OrderDisplayMonitor: display dispatch failed: {ex.Message}");
            }
        }

        private static string FormatTotalLine(decimal total)
        {
            var amountStr = total.ToString("0.00", CultureInfo.InvariantCulture);
            var label = Strings.DisplayTotalPrefix;
            var spaces = Math.Max(1, 20 - label.Length - amountStr.Length);
            return label + new string(' ', spaces) + amountStr;
        }

        private static string FormatItemAndTotalLine(decimal qty, decimal itemSum, decimal orderTotal)
        {
            var itemPart = qty == 1m
                ? itemSum.ToString("0.00", CultureInfo.InvariantCulture)
                : $"{qty:0.##}x {itemSum.ToString("0.00", CultureInfo.InvariantCulture)}";
            var totalPart = "T:" + orderTotal.ToString("0.00", CultureInfo.InvariantCulture);

            if (itemPart.Length + totalPart.Length + 1 <= 20)
            {
                var spaces = 20 - itemPart.Length - totalPart.Length;
                return itemPart + new string(' ', spaces) + totalPart;
            }

            return FormatTotalLine(orderTotal);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            SafeDispose(orderSubscription);
            SafeDispose(screenSubscription);
            SafeDispose(queueSubscription);
            SafeDispose(displayQueue);
        }

        private static void SafeDispose(IDisposable disposable)
        {
            if (disposable == null)
                return;

            try
            {
                disposable.Dispose();
            }
            catch (RemotingException)
            {
                // Host connection already closed
            }
            catch (Exception)
            {
                // Ignore cleanup errors
            }
        }

        private sealed class OrderDisplaySnapshot
        {
            public int ItemCount { get; set; }
            public int DiscountCount { get; set; }
            public int CustomerCount { get; set; }
            public int GuestCount { get; set; }
            public decimal Total { get; set; }
        }
    }
}
