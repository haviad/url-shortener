using System.Linq.Expressions;
using UrlShortener.Api.Domain;

namespace UrlShortener.Api.Dtos;

public sealed record CreateLinkRequest(string Url, string? Alias);

public sealed record SetEnabledRequest(bool? Enabled);

public sealed record LinkDto(
    Guid Id,
    string Code,
    string Url,
    bool Enabled,
    DateTimeOffset CreatedAt,
    int Clicks,
    DateTimeOffset? LastClickAt);

public sealed record ClickDto(long Id, DateTimeOffset At, string? Referrer);

/// <param name="PerMinute">Click counts for the last minutes, oldest first. The last entry is now.</param>
public sealed record LinkDetailDto(LinkDto Link, IReadOnlyList<int> PerMinute, IReadOnlyList<ClickDto> Recent);

/// <summary>Message pushed to browsers when someone follows a link.</summary>
public sealed record LinkClickedMessage(Guid LinkId, int Clicks, ClickDto Click);

public sealed record InfoDto(bool Simulator);

public static class DtoMapping
{
    /// <summary>Runs in the database, so the click count and last click come with the link.</summary>
    public static readonly Expression<Func<ShortLink, LinkDto>> AsLinkDto = l => new LinkDto(
        l.Id, l.Code, l.Url, l.Enabled, l.CreatedAt,
        l.Clicks.Count, l.Clicks.Max(c => (DateTimeOffset?)c.At));

    public static ClickDto ToDto(this Click c) => new(c.Id, c.At, c.Referrer);
}
