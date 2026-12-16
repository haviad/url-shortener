namespace UrlShortener.Api.Domain;

/// <summary>One visit to a short link. It keeps no IP address and no user agent.</summary>
public sealed class Click
{
    public const int ReferrerMaxLength = 255;

    private Click() { } // for EF Core

    public Click(Guid linkId, DateTimeOffset at, string? refererHeader)
    {
        LinkId = linkId;
        At = at;
        Referrer = HostOf(refererHeader);
    }

    public long Id { get; private set; }
    public Guid LinkId { get; private set; }
    public DateTimeOffset At { get; private set; }

    /// <summary>Host name of the page that held the link, or null when the browser sent none.</summary>
    public string? Referrer { get; private set; }

    private static string? HostOf(string? header) =>
        Uri.TryCreate(header, UriKind.Absolute, out var uri) && uri.Host is { Length: > 0 and <= ReferrerMaxLength } host
            ? host
            : null;
}
