using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Storage
{
    /// <summary>
    /// Thread-safe local JSON archive for Epson RT fiscal receipt quadruples.
    /// </summary>
    internal sealed class FiscalReceiptStore
    {
        private const int MaxRetainedRecords = 10000;
        private const int RetentionDays = 90;

        private readonly object syncRoot = new object();
        private readonly string filePath;
        private List<FiscalReceiptRecord> records = new List<FiscalReceiptRecord>();

        public FiscalReceiptStore(Guid deviceId, string baseDirectory = null)
        {
            var root = string.IsNullOrWhiteSpace(baseDirectory)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "Syrve",
                    "EpsonRtFiscalPlugin")
                : baseDirectory;

            Directory.CreateDirectory(root);
            filePath = Path.Combine(root, $"receipts_{deviceId:N}.json");
            Load();
        }

        public void SaveRecord(FiscalReceiptRecord record)
        {
            if (record == null)
                return;

            lock (syncRoot)
            {
                record.SavedAtUtc = DateTime.UtcNow;
                records.Add(record);
                PruneLocked();
                PersistLocked();
            }
        }

        public FiscalReceiptRecord FindForOrder(Guid orderId, int orderNumber, int? cancellingSaleNumber = null)
        {
            lock (syncRoot)
            {
                if (orderId != Guid.Empty)
                {
                    var byId = records.LastOrDefault(r => r.OrderId == orderId);
                    if (byId != null)
                        return byId;
                }

                if (orderNumber > 0)
                {
                    var byNum = records.LastOrDefault(r => r.OrderNumber == orderNumber);
                    if (byNum != null)
                        return byNum;
                }

                if (cancellingSaleNumber.HasValue && cancellingSaleNumber.Value > 0)
                {
                    var bySale = records.LastOrDefault(r => r.FiscalReceiptNumber == cancellingSaleNumber.Value);
                    if (bySale != null)
                        return bySale;
                }

                return null;
            }
        }

        public IReadOnlyList<FiscalReceiptRecord> GetRecent(int count)
        {
            lock (syncRoot)
            {
                return records
                    .OrderByDescending(r => r.SavedAtUtc)
                    .Take(Math.Max(1, count))
                    .ToList();
            }
        }

        public string GetLastKnownSerialNumber()
        {
            lock (syncRoot)
            {
                return records
                    .Select(r => r.SerialNumber)
                    .LastOrDefault(s => !string.IsNullOrWhiteSpace(s));
            }
        }

        private void Load()
        {
            lock (syncRoot)
            {
                try
                {
                    if (!File.Exists(filePath))
                    {
                        records = new List<FiscalReceiptRecord>();
                        return;
                    }

                    var json = File.ReadAllText(filePath);
                    records = JsonConvert.DeserializeObject<List<FiscalReceiptRecord>>(json)
                              ?? new List<FiscalReceiptRecord>();
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"FiscalReceiptStore: could not load '{filePath}': {ex.Message}");
                    records = new List<FiscalReceiptRecord>();
                }
            }
        }

        private void PruneLocked()
        {
            var cutoff = DateTime.UtcNow.AddDays(-RetentionDays);
            records = records
                .Where(r => r.SavedAtUtc >= cutoff)
                .OrderBy(r => r.SavedAtUtc)
                .ToList();

            if (records.Count > MaxRetainedRecords)
            {
                records = records.Skip(records.Count - MaxRetainedRecords).ToList();
            }
        }

        private void PersistLocked()
        {
            try
            {
                var tmpPath = filePath + ".tmp";
                var json = JsonConvert.SerializeObject(records, Formatting.Indented);
                File.WriteAllText(tmpPath, json);

                if (File.Exists(filePath))
                    File.Replace(tmpPath, filePath, null);
                else
                    File.Move(tmpPath, filePath);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"FiscalReceiptStore: failed to persist '{filePath}': {ex.Message}");
            }
        }
    }
}
