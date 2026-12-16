using UrlShortener.Api.Data;
using UrlShortener.Api.Domain;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;
using UrlShortener.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace UrlShortener.Tests.Services;

public class LinkServiceTests
{
    private readonly DbContextOptions<AppDbContext> _options = TestDb.NewOptions();
    private readonly FakeNotifier _notifier = new();
    private readonly TestClock _clock = new(new DateTimeOffset(2026, 12, 12, 8, 0, 30, TimeSpan.Zero));

    private AppDbContext NewDb() => new(_options);

    private LinkService NewService(AppDbContext db) => new(db, _notifier, _clock);

    private static CreateLinkRequest Link(string? alias = null) => new("https://example.com/page", alias);

    [Fact]
    public async Task Create_SavesTheLink_AndAnnouncesIt()
    {
        await using var db = NewDb();

        var dto = await NewService(db).CreateAsync(Link("docs"), default);

        await using var check = NewDb();
        Assert.Equal(dto.Id, (await check.Links.SingleAsync()).Id);
        Assert.Equal(dto, Assert.Single(_notifier.Created));
    }

    [Fact]
    public async Task Create_WithATakenAlias_SavesNothing()
    {
        await using var db = NewDb();
        var service = NewService(db);
        await service.CreateAsync(Link("docs"), default);

        await Assert.ThrowsAsync<CodeTakenException>(() => service.CreateAsync(Link("docs"), default));

        await using var check = NewDb();
        Assert.Equal(1, await check.Links.CountAsync());
        Assert.Single(_notifier.Created);
    }

    [Fact]
    public async Task Visit_SavesTheClick_ThenAnnounces_AndReturnsTheTarget()
    {
        await using var db = NewDb();
        var service = NewService(db);
        await service.CreateAsync(Link("docs"), default);

        // At the moment of the announcement the click must already be in the database.
        var savedAtAnnouncement = -1;
        _notifier.OnClick = async () =>
        {
            await using var other = NewDb();
            savedAtAnnouncement = await other.Clicks.CountAsync();
        };

        var url = await service.VisitAsync("docs", "https://github.com/x", default);

        Assert.Equal("https://example.com/page", url);
        Assert.Equal(1, savedAtAnnouncement);
        var message = Assert.Single(_notifier.Clicked);
        Assert.Equal(1, message.Clicks);
        Assert.Equal("github.com", message.Click.Referrer);
    }

    [Fact]
    public async Task Visit_OnALinkThatIsOff_RecordsNothing()
    {
        await using var db = NewDb();
        var service = NewService(db);
        var link = await service.CreateAsync(Link("docs"), default);
        var off = await service.SetEnabledAsync(link.Id, false, default);

        await Assert.ThrowsAsync<LinkOffException>(() => service.VisitAsync("docs", null, default));

        Assert.False(off!.Enabled);
        Assert.Equal(off, Assert.Single(_notifier.Changed));
        Assert.Empty(_notifier.Clicked);
        await using var check = NewDb();
        Assert.Empty(check.Clicks);
    }

    [Fact]
    public async Task UnknownLink_ReturnsNull()
    {
        await using var db = NewDb();
        var service = NewService(db);

        Assert.Null(await service.VisitAsync("nope", null, default));
        Assert.Null(await service.GetAsync(Guid.NewGuid(), default));
        Assert.Null(await service.SetEnabledAsync(Guid.NewGuid(), false, default));
    }

    [Fact]
    public async Task Get_CountsClicksPerMinute_AndListsNewestFirst()
    {
        await using var db = NewDb();
        var service = NewService(db);
        var link = await service.CreateAsync(Link("docs"), default);

        await service.VisitAsync("docs", null, default);   // 40 minutes before "now": outside the window
        _clock.Advance(TimeSpan.FromMinutes(38));
        await service.VisitAsync("docs", null, default);   // 2 minutes before "now"
        _clock.Advance(TimeSpan.FromMinutes(2));
        await service.VisitAsync("docs", null, default);
        await service.VisitAsync("docs", "https://t.co/a", default);

        var detail = await service.GetAsync(link.Id, default);

        Assert.Equal(4, detail!.Link.Clicks);
        Assert.Equal(_clock.GetUtcNow(), detail.Link.LastClickAt);
        Assert.Equal(LinkService.WindowMinutes, detail.PerMinute.Count);
        Assert.Equal(2, detail.PerMinute[^1]);
        Assert.Equal(1, detail.PerMinute[^3]);
        Assert.Equal(3, detail.PerMinute.Sum());
        Assert.Equal("t.co", detail.Recent[0].Referrer);
    }

    [Fact]
    public async Task List_ShowsClickCounts_NewestLinkFirst()
    {
        await using var db = NewDb();
        var service = NewService(db);
        await service.CreateAsync(Link("first"), default);
        _clock.Advance(TimeSpan.FromSeconds(1));
        await service.CreateAsync(Link("second"), default);
        await service.VisitAsync("first", null, default);

        var all = await service.ListAsync(default);

        Assert.Equal(["second", "first"], all.Select(l => l.Code));
        Assert.Equal([0, 1], all.Select(l => l.Clicks));
        Assert.Null(all[0].LastClickAt);
    }
}
