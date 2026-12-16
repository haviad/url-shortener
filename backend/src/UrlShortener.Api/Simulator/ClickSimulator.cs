using UrlShortener.Api.Domain;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Simulator;

/// <summary>
/// Demo only. Creates a few links and clicks them, so a fresh install shows live
/// updates. It goes through <see cref="LinkService"/>, like any client.
/// Turn it on with <c>Simulator__Enabled=true</c>.
/// </summary>
public sealed class ClickSimulator(IServiceScopeFactory scopes, ILogger<ClickSimulator> log) : BackgroundService
{
    private static readonly CreateLinkRequest[] Samples =
    [
        new("https://example.com/launch-notes", "launch"),
        new("https://go.dev/doc/", "go-docs"),
        new("https://learn.microsoft.com/aspnet/core/", "aspnet"),
        new("https://www.postgresql.org/docs/current/", "pg-docs"),
    ];

    private static readonly string?[] Referrers =
        [null, "https://news.ycombinator.com/", "https://github.com/", "https://www.linkedin.com/", "https://t.co/"];

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await SeedAsync(ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "Simulator could not create its links");
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var links = scope.ServiceProvider.GetRequiredService<LinkService>();
                // Earlier samples get more clicks, so the list does not look even.
                var sample = Samples[Math.Min(Random.Shared.Next(Samples.Length), Random.Shared.Next(Samples.Length))];
                await links.VisitAsync(sample.Alias!, Referrers[Random.Shared.Next(Referrers.Length)], ct);
            }
            catch (LinkOffException)
            {
                // Someone turned this link off. That is expected.
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning(e, "Simulator step failed");
            }
        }
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var links = scope.ServiceProvider.GetRequiredService<LinkService>();
        var taken = (await links.ListAsync(ct)).Select(l => l.Code).ToHashSet();
        foreach (var sample in Samples.Where(s => !taken.Contains(s.Alias!)))
        {
            await links.CreateAsync(sample, ct);
        }
    }
}
