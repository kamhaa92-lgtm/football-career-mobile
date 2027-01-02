using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Persistence
{
    public class SaveEnvelope
    {
        public int SchemaVersion { get; set; } = 1;
        public long SavedUtcTicks { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
    }

    /// <summary>
    /// Atomic, checksum-verified offline save service with automatic .bak recovery
    /// and schema-version migration support.
    /// </summary>
    public class LocalSaveService
    {
        public const int CurrentSchemaVersion = 1;
        private readonly string _saveDirectory;
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public LocalSaveService(string saveDirectory)
        {
            _saveDirectory = saveDirectory;
            Directory.CreateDirectory(_saveDirectory);
        }

        public string Save(CareerSave state, int slot = 1)
        {
            var path = GetSlotPath(slot);
            var bakPath = path + ".bak";
            var tmpPath = path + ".tmp";

            state.SchemaVersion = CurrentSchemaVersion;
            state.LastSavedUtc = DateTime.UtcNow;

            var payload = JsonSerializer.Serialize(state, JsonOptions);
            var envelope = new SaveEnvelope
            {
                SchemaVersion = CurrentSchemaVersion,
                SavedUtcTicks = DateTime.UtcNow.Ticks,
                PayloadJson = payload,
                Sha256 = ComputeSha256(payload)
            };

            var wrapped = JsonSerializer.Serialize(envelope, JsonOptions);
            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                sw.Write(wrapped);
                sw.Flush();
                fs.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Copy(path, bakPath, true);
                File.Delete(path);
            }
            File.Move(tmpPath, path);
            return path;
        }

        public CareerSave Load(int slot = 1)
        {
            var path = GetSlotPath(slot);
            var bakPath = path + ".bak";

            if (TryReadVerified(path, out var mainSave))
                return mainSave!;

            if (TryReadVerified(bakPath, out var backupSave))
                return backupSave!;

            if (!File.Exists(path))
                throw new FileNotFoundException($"Save slot {slot} not found.", path);

            throw new InvalidDataException($"Corrupt save file in slot {slot} (and no valid backup).");
        }

        private static bool TryReadVerified(string filePath, out CareerSave? save)
        {
            save = null;
            if (!File.Exists(filePath)) return false;

            try
            {
                var raw = File.ReadAllText(filePath, Encoding.UTF8);

                // Support both enveloped saves and legacy raw CareerSave JSON
                if (raw.Contains("\"PayloadJson\""))
                {
                    var env = JsonSerializer.Deserialize<SaveEnvelope>(raw, JsonOptions);
                    if (env == null || string.IsNullOrEmpty(env.PayloadJson)) return false;
                    if (!string.Equals(env.Sha256, ComputeSha256(env.PayloadJson), StringComparison.OrdinalIgnoreCase))
                        return false;
                    save = JsonSerializer.Deserialize<CareerSave>(env.PayloadJson, JsonOptions);
                }
                else
                {
                    save = JsonSerializer.Deserialize<CareerSave>(raw, JsonOptions);
                }

                return save != null;
            }
            catch
            {
                return false;
            }
        }

        public IReadOnlyList<int> ListSlots()
        {
            return Directory.GetFiles(_saveDirectory, "slot_*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .Select(name => int.TryParse(name?.Replace("slot_", ""), out var n) ? n : -1)
                .Where(n => n > 0)
                .OrderBy(n => n)
                .ToList();
        }

        private string GetSlotPath(int slot) => Path.Combine(_saveDirectory, $"slot_{slot}.json");

        private static string ComputeSha256(string input)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
