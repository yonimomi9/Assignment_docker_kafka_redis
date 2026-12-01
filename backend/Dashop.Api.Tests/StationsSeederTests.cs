using Dashop.Api.Infrastructure;
using Dashop.Api.Models;

namespace Dashop.Api.Tests;

public sealed class StationsSeederTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dashop-tests-" + Guid.NewGuid());
    private string FilePath => Path.Combine(_folder, "stations.json");

    private StationsSeeder CreateSeeder(out JsonFileStore<Station> store)
    {
        store = new JsonFileStore<Station>(FilePath);
        return new StationsSeeder(store, TimeProvider.System);
    }

    [Fact]
    public async Task Seeds_both_blocked_and_released_stations()
    {
        await CreateSeeder(out var store).SeedAsync();

        var stations = await store.ReadAllAsync();

        Assert.Equal(25, stations.Count);
        Assert.Contains(stations, s => s.Status == StationStatus.Blocked);
        Assert.Contains(stations, s => s.Status == StationStatus.Released);
        Assert.Contains(stations, s => s.IsReleaseExpired(DateTimeOffset.UtcNow)); // for testing the expiry step later
    }

    [Fact]
    public async Task Saves_hebrew_readable_and_enums_and_names_as_in_the_design()
    {
        await CreateSeeder(out _).SeedAsync();

        var text = await File.ReadAllTextAsync(FilePath);

        Assert.Contains("מידע לא זמין", text);
        Assert.DoesNotContain(@"\u05", text);
        Assert.Contains("\"switchDetails\"", text);
        Assert.Contains("\"operatingSystem\"", text);
        Assert.Contains("\"blockType\"", text);
        Assert.Contains("\"status\": \"Blocked\"", text);
    }

    [Fact]
    public async Task Does_not_overwrite_an_existing_file()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(FilePath, "[]");

        await CreateSeeder(out var store).SeedAsync();

        Assert.Empty(await store.ReadAllAsync());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
