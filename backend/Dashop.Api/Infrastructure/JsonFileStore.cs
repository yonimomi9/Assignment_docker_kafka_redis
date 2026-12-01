using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// Reads and writes one JSON file that holds a list of <typeparamref name="T"/>.
/// One instance per file. A lock keeps readers and writers apart, and every
/// write goes to a temp file first and then replaces the real file.
/// </summary>
public sealed class JsonFileStore<T>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Keep Hebrew (and other non-ASCII text) readable in the file instead of א escapes.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // Enums are saved as words ("Blocked"), not numbers.
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JsonFileStore(string filePath)
    {
        _filePath = filePath;
    }

    public bool Exists() => File.Exists(_filePath);

    public async Task<List<T>> ReadAllAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            return await ReadUnlockedAsync(ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task WriteAllAsync(IEnumerable<T> items, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            await WriteUnlockedAsync(items, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Read, change and save as one step, so no one else writes in between.</summary>
    public async Task UpdateAsync(Action<List<T>> change, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var items = await ReadUnlockedAsync(ct);
            change(items);
            await WriteUnlockedAsync(items, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<T>> ReadUnlockedAsync(CancellationToken ct)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct) ?? [];
    }

    private async Task WriteUnlockedAsync(IEnumerable<T> items, CancellationToken ct)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = _filePath + ".tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, items, JsonOptions, ct);
        }

        File.Move(tempPath, _filePath, overwrite: true);
    }
}
