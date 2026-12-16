using UrlShortener.Api.Domain;

namespace UrlShortener.Tests.Domain;

public class ShortLinkTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithoutAlias_MakesASevenCharacterCode()
    {
        var a = ShortLink.Create("https://example.com", null, Now);
        var b = ShortLink.Create("https://example.com", " ", Now);

        Assert.Matches("^[0-9A-Za-z]{7}$", a.Code);
        Assert.NotEqual(a.Code, b.Code);
        Assert.True(a.Enabled);
    }

    [Fact]
    public void Create_WithAlias_TrimsAndKeepsIt()
    {
        Assert.Equal("my-link_1", ShortLink.Create("https://example.com", " my-link_1 ", Now).Code);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("a/b/c")]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456")]
    public void Create_WithABadAlias_Throws(string alias)
    {
        Assert.Throws<DomainException>(() => ShortLink.Create("https://example.com", alias, Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/file")]
    public void Create_WithATargetThatIsNotAWebAddress_Throws(string? url)
    {
        Assert.Throws<DomainException>(() => ShortLink.Create(url!, null, Now));
    }

    [Fact]
    public void Create_EncodesTheTarget_SoItIsSafeInAHeader()
    {
        var link = ShortLink.Create("https://example.com/a b\r\nx: y", null, Now);

        Assert.DoesNotContain(link.Url, c => c is ' ' or '\r' or '\n');
    }

    [Fact]
    public void Create_TurnsAnInternationalHostIntoAscii()
    {
        var link = ShortLink.Create("https://bücher.example/straße?q=ü#é", null, Now);

        Assert.Equal("https://xn--bcher-kva.example/stra%C3%9Fe?q=%C3%BC#%C3%A9", link.Url);
    }

    [Fact]
    public void Create_WithAHostThatCannotBeEncoded_Throws()
    {
        var url = $"https://{new string('ü', 70)}.example/";

        Assert.Throws<DomainException>(() => ShortLink.Create(url, null, Now));
    }

    [Fact]
    public void Create_WithATooLongTarget_Throws()
    {
        var url = "https://example.com/" + new string('a', ShortLink.UrlMaxLength);

        Assert.Throws<DomainException>(() => ShortLink.Create(url, null, Now));
    }

    [Theory]
    [InlineData("https://news.ycombinator.com/item?id=1", "news.ycombinator.com")]
    [InlineData("not a url", null)]
    [InlineData(null, null)]
    public void Click_KeepsOnlyTheReferrerHost(string? header, string? host)
    {
        Assert.Equal(host, new Click(Guid.NewGuid(), Now, header).Referrer);
    }
}
