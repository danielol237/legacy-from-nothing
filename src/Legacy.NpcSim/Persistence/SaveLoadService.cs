using System;
using System.IO;
using System.Text.Json;
using Legacy.NpcSim.Core;

namespace Legacy.NpcSim.Persistence;

public enum LoadStatus
{
    Success,
    MissingFile,
    CorruptFile,
    UnsupportedVersion,
    InvalidDocument
}

public sealed class LoadResult
{
    public LoadStatus Status { get; init; }
    public SaveDocument? Document { get; init; }
    public bool IsSuccess => Status == LoadStatus.Success && Document is not null;
}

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
        try
        {
            var json = JsonSerializer.Serialize(document, Options);
            File.WriteAllText(tmp, json);

            if (File.Exists(path))
            {
                File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(tmp, path);
            }
        }
        catch
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* best effort */ }
            throw;
        }
    }

    public static SaveDocument? TryLoad(string path) => TryLoad(path, out _).Document;

    public static LoadResult TryLoad(string path, out LoadStatus status)
    {
        status = LoadStatus.MissingFile;
        if (string.IsNullOrWhiteSpace(path))
        {
            status = LoadStatus.InvalidDocument;
            return new LoadResult { Status = status };
        }
        if (!File.Exists(path))
        {
            // try backup then temp
            var bak = path + ".bak";
            if (File.Exists(bak))
            {
                var r = TryReadDocument(bak, out var s);
                if (r is not null) { status = LoadStatus.Success; return new LoadResult { Status = status, Document = r }; }
            }
            var tmp = path + ".tmp";
            if (File.Exists(tmp))
            {
                var r = TryReadDocument(tmp, out var s);
                if (r is not null) { status = LoadStatus.Success; return new LoadResult { Status = status, Document = r }; }
            }
            return new LoadResult { Status = LoadStatus.MissingFile };
        }

        var result = TryReadDocument(path, out var st);
        if (result is not null)
        {
            status = LoadStatus.Success;
            return new LoadResult { Status = status, Document = result };
        }
        status = st;

        // recovery attempts
        var backup = path + ".bak";
        if (File.Exists(backup))
        {
            var r = TryReadDocument(backup, out var s);
            if (r is not null)
            {
                status = LoadStatus.Success;
                return new LoadResult { Status = status, Document = r };
            }
        }
        var temporary = path + ".tmp";
        if (File.Exists(temporary))
        {
            var r = TryReadDocument(temporary, out var s);
            if (r is not null)
            {
                status = LoadStatus.Success;
                return new LoadResult { Status = status, Document = r };
            }
        }
        return new LoadResult { Status = status };
    }

    private static SaveDocument? TryReadDocument(string path, out LoadStatus status)
    {
        status = LoadStatus.CorruptFile;
        try
        {
            var json = File.ReadAllText(path);
            var doc = JsonSerializer.Deserialize<SaveDocument>(json, Options);
            if (doc is null)
            {
                status = LoadStatus.InvalidDocument;
                return null;
            }
            if (doc.Version <= 0 || doc.Version > CurrentVersion)
            {
                status = LoadStatus.UnsupportedVersion;
                return null;
            }
            // null-safety
            doc.Npcs ??= new();
            doc.Regions ??= new();

            // validate NPCs
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var n in doc.Npcs)
            {
                if (n is null) { status = LoadStatus.InvalidDocument; return null; }
                if (string.IsNullOrWhiteSpace(n.Id) || !NpcId.TryParse(n.Id, out _))
                { status = LoadStatus.InvalidDocument; return null; }
                if (!seen.Add(n.Id)) { status = LoadStatus.InvalidDocument; return null; }
                if (!Enum.IsDefined(typeof(Core.SimulationTier), n.Tier))
                { status = LoadStatus.InvalidDocument; return null; }
            }
            status = LoadStatus.Success;
            return doc;
        }
        catch (JsonException)
        {
            status = LoadStatus.CorruptFile;
            return null;
        }
        catch
        {
            status = LoadStatus.CorruptFile;
            return null;
        }
    }
}
