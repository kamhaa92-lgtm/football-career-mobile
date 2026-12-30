using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Persistence
{
    public class LocalSaveService
    {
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
            var tmpPath = path + ".tmp";
            var json = JsonSerializer.Serialize(state, JsonOptions);
            File.WriteAllText(tmpPath, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmpPath, path);
            return path;
        }

        public CareerSave Load(int slot = 1)
        {
            var path = GetSlotPath(slot);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Save slot {slot} not found.", path);

            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<CareerSave>(json, JsonOptions)
                ?? throw new InvalidDataException($"Corrupt save file in slot {slot}.");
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
    }
}
