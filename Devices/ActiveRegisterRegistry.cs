using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Devices
{
    /// <summary>
    /// Tracks active EpsonCashRegister instances created by SyrveFront on this terminal.
    /// </summary>
    internal sealed class ActiveRegisterRegistry
    {
        private readonly ConcurrentDictionary<Guid, EpsonCashRegister> registers =
            new ConcurrentDictionary<Guid, EpsonCashRegister>();

        public void Register(EpsonCashRegister register)
        {
            if (register == null)
                return;

            registers[register.DeviceId] = register;
        }

        public void Unregister(Guid deviceId)
        {
            registers.TryRemove(deviceId, out _);
        }

        public EpsonCashRegister GetPrimaryRunning()
        {
            return registers.Values.FirstOrDefault(r => r.IsRunning)
                   ?? registers.Values.FirstOrDefault();
        }

        public IReadOnlyList<EpsonCashRegister> GetAll()
        {
            return registers.Values.ToList();
        }
    }
}
