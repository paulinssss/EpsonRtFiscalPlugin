using System;
using System.Collections.Concurrent;
using Resto.Front.Api.EpsonRtFiscalPlugin.Protocol;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Services
{
    /// <summary>
    /// Thread-safe in-memory store for per-order Smart Receipt emission mode overrides
    /// toggled by the operator on SyrveFront's Payment Screen.
    /// </summary>
    internal sealed class ReceiptEmissionOverrideStore
    {
        private readonly ConcurrentDictionary<Guid, ReceiptEmissionMode> overridesByOrderId =
            new ConcurrentDictionary<Guid, ReceiptEmissionMode>();

        public void Set(Guid orderId, ReceiptEmissionMode mode)
        {
            if (orderId == Guid.Empty)
                return;

            overridesByOrderId[orderId] = mode;
        }

        public ReceiptEmissionMode? Get(Guid orderId)
        {
            if (orderId == Guid.Empty)
                return null;

            return overridesByOrderId.TryGetValue(orderId, out var mode)
                ? mode
                : (ReceiptEmissionMode?)null;
        }

        public ReceiptEmissionMode? Take(Guid orderId)
        {
            if (orderId == Guid.Empty)
                return null;

            return overridesByOrderId.TryRemove(orderId, out var mode)
                ? mode
                : (ReceiptEmissionMode?)null;
        }
    }
}
