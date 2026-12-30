using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediaGrab.Models;

namespace MediaGrab.Services;

/// <summary>
/// Descargas terminadas, de la más reciente a la más antigua, guardadas en %APPDATA%\MediaGrab\history.json.
/// </summary>
internal sealed class DownloadHistory
{
    public const int MaxEntries = 300;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string filePath;
    private readonly List<HistoryEntry> entries;

    public DownloadHistory(string filePath = null)
    {
        this.filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MediaGrab", "history.json");
        entries = Load(this.filePath);
    }

    public IReadOnlyList<HistoryEntry> Entries => entries;

    public void Add(HistoryEntry entry)
    {
        entries.Insert(0, entry);

        if (entries.Count > MaxEntries)
        {
            entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
        }

        Save();
    }

    public void Remove(HistoryEntry entry)
    {
        if (entries.Remove(entry))
        {
            Save();
        }
    }

    public void Clear()
    {
        entries.Clear();
        Save();
    }

    private static List<HistoryEntry> Load(string path)
    {
        try
        {
            List<HistoryEntry> loaded = File.Exists(path)
                ? JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(path), JsonOptions) ?? []
                : [];
            loaded.RemoveAll(entry => entry == null);
            return loaded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
            File.WriteAllText(filePath, JsonSerializer.Serialize(entries, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Perder el historial no debe impedir usar la aplicación.
        }
    }
}
