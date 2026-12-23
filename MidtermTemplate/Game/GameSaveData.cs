using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace MidtermTemplate
{
    public sealed class GameSaveData
    {
        public int Version { get; set; } = 6;
        public int Sanity { get; set; }
        public double ElapsedGameSeconds { get; set; }
        public string Mission { get; set; } = "Inspect your body";
        public int HumanDeaths { get; set; }
        public int GhostPopulation { get; set; }
        public bool HasWeapon { get; set; }
        public List<int> InitializedScreens { get; set; } = new();
        public List<SavedNPCCount> NPCCounts { get; set; } = new();
        public List<string> StoryFlags { get; set; } = new();
    }

    public sealed class SavedNPCCount
    {
        public int Screen { get; set; }
        public string TextureName { get; set; } = "";
        public string DialogueId { get; set; } = "";
        public bool IsGhost { get; set; }
        public int Count { get; set; }
        public float AnchorX { get; set; }
        public float AnchorY { get; set; }
    }

    public sealed class LoopProgressData
    {
        public HashSet<string> CompletedEndings { get; set; } = new();
        public int CurrentSanity { get; set; } = 100;
    }

    public static class SaveSystem
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        private static string EndingProgressPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MidtermTemplate", "ending_progress.json");

        public static LoopProgressData LoadLoopProgress()
        {
            try
            {
                if (!File.Exists(EndingProgressPath))
                    return new LoopProgressData();

                string json = File.ReadAllText(EndingProgressPath).Trim();
                if (json.StartsWith("["))
                {
                    HashSet<string> legacy = JsonSerializer.Deserialize<HashSet<string>>(json)
                        ?? new HashSet<string>();
                    return new LoopProgressData
                    {
                        CompletedEndings = legacy,
                        CurrentSanity = 100
                    };
                }

                LoopProgressData data = JsonSerializer.Deserialize<LoopProgressData>(json)
                    ?? new LoopProgressData();
                data.CompletedEndings ??= new HashSet<string>();
                data.CurrentSanity = data.CurrentSanity > 0
                    ? Math.Clamp(data.CurrentSanity, 1, 100)
                    : 100;
                return data;
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is UnauthorizedAccessException ||
                                               exception is JsonException ||
                                               exception is ArgumentException)
            {
                return new LoopProgressData();
            }
        }

        public static void SaveLoopProgress(LoopProgressData data)
        {
            string directory = Path.GetDirectoryName(EndingProgressPath);
            Directory.CreateDirectory(directory);
            File.WriteAllText(EndingProgressPath, JsonSerializer.Serialize(data, JsonOptions));
        }

        public static string SavePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MidtermTemplate", "save.json");

        public static bool TrySave(GameSaveData data, out string message)
        {
            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                Directory.CreateDirectory(directory);
                File.WriteAllText(SavePath, JsonSerializer.Serialize(data, JsonOptions));
                message = "Game saved.";
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is UnauthorizedAccessException ||
                                               exception is JsonException ||
                                               exception is ArgumentException)
            {
                message = $"Save failed: {exception.Message}";
                return false;
            }
        }

        public static bool TryLoad(out GameSaveData data, out string message)
        {
            data = null;
            try
            {
                if (!File.Exists(SavePath))
                {
                    message = "No save file found.";
                    return false;
                }

                data = JsonSerializer.Deserialize<GameSaveData>(File.ReadAllText(SavePath));
                if (data == null || (data.Version < 3 || data.Version > 6))
                {
                    data = null;
                    message = "Save file is invalid or from an unsupported version.";
                    return false;
                }

                data.Version = 6;
                data.Mission ??= "Inspect your body";

                message = "Game loaded.";
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is UnauthorizedAccessException ||
                                               exception is JsonException ||
                                               exception is ArgumentException)
            {
                data = null;
                message = $"Load failed: {exception.Message}";
                return false;
            }
        }
    }
}
