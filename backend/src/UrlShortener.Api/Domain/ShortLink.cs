using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace UrlShortener.Api.Domain;

public sealed partial class ShortLink
{
    public const int UrlMaxLength = 2048;
    public const int CodeMaxLength = 32;
    private const int GeneratedLength = 7;
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    private ShortLink() { } // for EF Core

    public Guid Id { get; private set; }
    public string Code { get; private set; } = "";
    public string Url { get; private set; } = "";
    public bool Enabled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public List<Click> Clicks { get; } = [];

    /// <summary>Makes a link. Without an alias, the code is 7 random characters.</summary>
    public static ShortLink Create(string url, string? alias, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Url = RequireWebUrl(url),
        Code = string.IsNullOrWhiteSpace(alias)
            ? RandomNumberGenerator.GetString(Alphabet, GeneratedLength)
            : RequireAlias(alias.Trim()),
        Enabled = true,
        CreatedAt = now,
    };

    public void SetEnabled(bool enabled) => Enabled = enabled;

    // Only http and https. A "javascript:" target would run script for whoever follows the link.
    private static string RequireWebUrl(string? text)
    {
        if (!Uri.TryCreate(text?.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("Enter a full web address that starts with http:// or https://.");
        }
        var target = AsciiHost(uri).AbsoluteUri;
        return target.Length <= UrlMaxLength
            ? target
            : throw new DomainException($"The address must be {UrlMaxLength} characters or fewer.");
    }

    // A Location header takes ASCII only. AbsoluteUri escapes the path, but keeps a host such as "bücher.example".
    private static Uri AsciiHost(Uri uri)
    {
        if (Ascii.IsValid(uri.Host))
        {
            return uri;
        }
        try
        {
            // IdnHost gives the Unicode name back, with no error, when it cannot encode it.
            var encoded = new UriBuilder(uri) { Host = uri.IdnHost }.Uri;
            if (Ascii.IsValid(encoded.AbsoluteUri))
            {
                return encoded;
            }
        }
        catch (UriFormatException)
        {
            // Same answer as a name that did not encode.
        }
        throw new DomainException("The host name in this address is not valid.");
    }

    private static string RequireAlias(string alias) =>
        AliasPattern().IsMatch(alias)
            ? alias
            : throw new DomainException($"An alias is 3 to {CodeMaxLength} letters, numbers, \"-\" or \"_\".");

    [GeneratedRegex(@"^[A-Za-z0-9_-]{3,32}\z")]
    private static partial Regex AliasPattern();
}
