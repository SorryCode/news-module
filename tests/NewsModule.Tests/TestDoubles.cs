using NewsModule.Application.Abstractions;

namespace NewsModule.Tests;

/// <summary>Керований годинник: дозволяє перевіряти відкладену публікацію без очікування.</summary>
internal sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    public DateTime ToUtc(DateTime local) => DateTime.SpecifyKind(local, DateTimeKind.Utc);

    public DateTime ToLocal(DateTime utc) => utc;
}

internal sealed class FakeImageStorage : IImageStorage
{
    public List<string> Saved { get; } = new();

    public List<string> Deleted { get; } = new();

    public Task<string> SaveCoverAsync(Stream content, long length, CancellationToken ct = default)
    {
        var name = $"file{Saved.Count + 1}.webp";
        Saved.Add(name);
        return Task.FromResult(name);
    }

    public Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        Deleted.Add(fileName);
        return Task.CompletedTask;
    }
}
