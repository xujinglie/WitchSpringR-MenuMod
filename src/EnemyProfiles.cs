using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using BepInEx;

namespace WSMenuMod
{
    internal static class EnemyProfiles
    {
        private const int Version = 1;
        private static readonly string[] IntFields = { "MaxHp", "Str", "Sp", "Def", "Agt", "BodySize", "BodyType", "SkillType" };
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true,
        };
        private static string ProfilePath => Path.Combine(Paths.ConfigPath, "WSMenuMod.enemy-stats.json");

        public static int Save()
        {
            var rows = Game.SnapshotEnemyOverrides();
            string path = ProfilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(new { Version, Enemies = rows }, Json));
                File.Move(temp, path, true);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            return rows.Count;
        }

        public static int Load()
        {
            using var file = File.OpenRead(ProfilePath);
            return Game.ReplaceEnemyOverrides(Read(file));
        }

        internal static List<Game.EnemyStatRow> Read(Stream file)
        {
            using var document = JsonDocument.Parse(file);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("Version", out var version) || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out int number) || number != Version
                || !root.TryGetProperty("Enemies", out var enemies) || enemies.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Unsupported enemy profile format.");

            var rows = new List<Game.EnemyStatRow>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemy in enemies.EnumerateArray())
            {
                if (enemy.ValueKind != JsonValueKind.Object
                    || !enemy.TryGetProperty("Id", out var id) || id.ValueKind != JsonValueKind.String
                    || !enemy.TryGetProperty("DefRatePhysical", out _)
                    || !enemy.TryGetProperty("DefRateMagic", out _))
                    throw new InvalidDataException("Incomplete enemy profile row.");

                foreach (string field in IntFields)
                {
                    if (!enemy.TryGetProperty(field, out var value) || value.ValueKind != JsonValueKind.Number
                        || !value.TryGetInt32(out int numeric) || numeric < (field == "MaxHp" ? 1 : 0))
                        throw new InvalidDataException("Invalid enemy profile value: " + field);
                }

                var row = enemy.Deserialize<Game.EnemyStatRow>(Json);
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id)
                    || !float.IsFinite(row.DefRatePhysical) || !float.IsFinite(row.DefRateMagic))
                    throw new InvalidDataException("Invalid or duplicate enemy ID: " + row.Id);
                rows.Add(row);
            }
            return rows;
        }
    }
}
