using UrlShortener.Api.Data;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace UrlShortener.Tests.Support;

public sealed class TestClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>Records what the service announced. An optional hook runs at each call.</summary>
public sealed class FakeNotifier : ILinkNotifier
{
    public List<LinkDto> Created { get; } = [];
    public List<LinkDto> Changed { get; } = [];
    public List<LinkClickedMessage> Clicked { get; } = [];
    public Func<Task>? OnClick { get; set; }

    public Task LinkCreatedAsync(LinkDto link)
    {
        Created.Add(link);
        return Task.CompletedTask;
    }

    public Task LinkChangedAsync(LinkDto link)
    {
        Changed.Add(link);
        return Task.CompletedTask;
    }

    public async Task LinkClickedAsync(LinkClickedMessage message)
    {
        Clicked.Add(message);
        if (OnClick is not null) await OnClick();
    }
}

public static class TestDb
{
    public static DbContextOptions<AppDbContext> NewOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
}
