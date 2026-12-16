using UrlShortener.Api.Data;
using UrlShortener.Api.Domain;
using UrlShortener.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace UrlShortener.Api.Services;

/// <summary>Pushes link events to connected clients.</summary>
public interface ILinkNotifier
{
    Task LinkCreatedAsync(LinkDto link);
    Task LinkChangedAsync(LinkDto link);
    Task LinkClickedAsync(LinkClickedMessage message);
}

/// <summary>Every change and every visit goes through here. Clients are told only after the save worked.</summary>
public sealed class LinkService(AppDbContext db, ILinkNotifier notifier, TimeProvider clock)
{
    public const int ListLimit = 200;
    public const int RecentLimit = 20;
    public const int WindowMinutes = 30;

    public async Task<IReadOnlyList<LinkDto>> ListAsync(CancellationToken ct) =>
        await db.Links.AsNoTracking()
            .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Take(ListLimit).Select(DtoMapping.AsLinkDto).ToListAsync(ct);

    public async Task<LinkDetailDto?> GetAsync(Guid id, CancellationToken ct)
    {
        if (await FindDtoAsync(id, ct) is not { } link)
        {
            return null;
        }

        var clicks = db.Clicks.AsNoTracking().Where(c => c.LinkId == id);
        var recent = await clicks.OrderByDescending(c => c.At).ThenByDescending(c => c.Id)
            .Take(RecentLimit).ToListAsync(ct);

        var now = clock.GetUtcNow();
        var thisMinute = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute));
        var from = thisMinute.AddMinutes(1 - WindowMinutes);
        var perMinute = new int[WindowMinutes];
        foreach (var at in await clicks.Where(c => c.At >= from).Select(c => c.At).ToListAsync(ct))
        {
            perMinute[Math.Min(WindowMinutes - 1, (int)(at - from).TotalMinutes)]++;
        }

        return new LinkDetailDto(link, perMinute, recent.Select(c => c.ToDto()).ToArray());
    }

    public async Task<LinkDto> CreateAsync(CreateLinkRequest request, CancellationToken ct)
    {
        var link = ShortLink.Create(request.Url, request.Alias, clock.GetUtcNow());
        if (await db.Links.AnyAsync(l => l.Code == link.Code, ct))
        {
            throw new CodeTakenException(link.Code);
        }

        db.Links.Add(link);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Two requests can pass the check above together. The unique index settles it.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new CodeTakenException(link.Code);
        }

        var dto = new LinkDto(link.Id, link.Code, link.Url, link.Enabled, link.CreatedAt, 0, null);
        await notifier.LinkCreatedAsync(dto);
        return dto;
    }

    /// <returns>The updated link, or null when no link has this id.</returns>
    public async Task<LinkDto?> SetEnabledAsync(Guid id, bool enabled, CancellationToken ct)
    {
        var link = await db.Links.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (link is null)
        {
            return null;
        }

        link.SetEnabled(enabled);
        await db.SaveChangesAsync(ct);

        var dto = await FindDtoAsync(id, ct);
        await notifier.LinkChangedAsync(dto!);
        return dto;
    }

    /// <summary>Records one click.</summary>
    /// <returns>The address to send the visitor to, or null when no link has this code.</returns>
    public async Task<string?> VisitAsync(string code, string? refererHeader, CancellationToken ct)
    {
        var link = await db.Links.AsNoTracking().FirstOrDefaultAsync(l => l.Code == code, ct);
        if (link is null)
        {
            return null;
        }
        if (!link.Enabled)
        {
            throw new LinkOffException();
        }

        var click = new Click(link.Id, clock.GetUtcNow(), refererHeader);
        db.Clicks.Add(click);
        await db.SaveChangesAsync(ct);

        var total = await db.Clicks.CountAsync(c => c.LinkId == link.Id, ct);
        await notifier.LinkClickedAsync(new LinkClickedMessage(link.Id, total, click.ToDto()));
        return link.Url;
    }

    private Task<LinkDto?> FindDtoAsync(Guid id, CancellationToken ct) =>
        db.Links.AsNoTracking().Where(l => l.Id == id).Select(DtoMapping.AsLinkDto).FirstOrDefaultAsync(ct);
}
