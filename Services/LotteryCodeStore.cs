using System;
using System.Collections.Concurrent;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Services
{
    /// <summary>
    /// Thread-safe in-memory store holding Italian Receipt Lottery codes entered on the payment screen per OrderId.
    /// </summary>
    internal sealed class LotteryCodeStore
    {
        private readonly ConcurrentDictionary<Guid, string> codesByOrderId = new ConcurrentDictionary<Guid, string>();

        public void Set(Guid orderId, string code)
        {
            if (orderId == Guid.Empty)
                return;

            if (string.IsNullOrWhiteSpace(code))
            {
                codesByOrderId.TryRemove(orderId, out _);
                return;
            }

            codesByOrderId[orderId] = code.Trim().ToUpperInvariant();
        }

        public string Get(Guid orderId)
        {
            if (orderId == Guid.Empty)
                return null;

            return codesByOrderId.TryGetValue(orderId, out var code) ? code : null;
        }

        public string Take(Guid orderId)
        {
            if (orderId == Guid.Empty)
                return null;

            return codesByOrderId.TryRemove(orderId, out var code) ? code : null;
        }
    }
}
