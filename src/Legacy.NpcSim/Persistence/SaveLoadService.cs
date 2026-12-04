using System;
using System.IO;
using System.Text.Json;

namespace Legacy.NpcSim.Persistence;

/// <summary>Version-aware JSON save/load with atomic writes and safe recovery.</summary>
public static class SaveLoadService
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static void Save(string path, SaveDocument document)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path required.", nameof(path));
        if (document is null) throw new ArgumentNullException(nameof(document));

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var tmp = path + ".tmp";
        var json = JsonSerializer.Serialize(document, Options);
        File.WriteAllText(tmp, json);

        // Atomic replace where possible.
        if (File.Exists(path))
        {
            File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
            try { File.Delete(path + ".bak"); } catch { /* best effort */ }
        }
        else
        {
            File.Move(tmp, path);
        }
    }

    /// <summary>Returns null if file missing or invalid/incomplete.</summary>
    public static SaveDocument? TryLoad(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var json = File.ReadAllText(path);
            var doc = JsonSerializer.Deserialize<SaveDocument>(json, Options);
            if (doc is null || doc.Version <= 0 || doc.Version > CurrentVersion) return null;
            return doc;
        }
        catch
        {
            // Safe recovery: attempt backup.
            var bak = path + ".bak";
            if (File.Exists(bak))
            {
                try
                {
                    var json = File.ReadAllText(bak);
                    var doc = JsonSerializer.Deserialize<SaveDocument>(json, Options);
                    if (doc is not null && doc.Version > 0 && doc.Version <= CurrentVersion) return doc;
                }
                catch { /* ignore */ }
            }
            return null;
        }
    }
}
