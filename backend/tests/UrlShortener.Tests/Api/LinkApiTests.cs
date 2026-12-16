using System.Net;
using System.Net.Http.Json;
using UrlShortener.Api.Dtos;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace UrlShortener.Tests.Api;

public class LinkApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Redirects stay unfollowed, so the tests can read the status and the Location header.
    private readonly HttpClient _http = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<LinkDto> CreateLink(string url = "https://example.com/page")
    {
        var res = await _http.PostAsJsonAsync("/api/links", new { url });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<LinkDto>())!;
    }

    [Fact]
    public async Task Create_Returns201WithLocation()
    {
        var res = await _http.PostAsJsonAsync("/api/links", new { url = "https://example.com" });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var link = await res.Content.ReadFromJsonAsync<LinkDto>();
        Assert.Equal($"/api/links/{link!.Id}", res.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("""{"url":"javascript:alert(1)"}""")]
    [InlineData("""{"url":"https://example.com","alias":"a b"}""")]
    [InlineData("{}")]
    [InlineData("not json")]
    public async Task Create_WithBadInput_Returns400Problem(string body)
    {
        var res = await _http.PostAsync("/api/links", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Create_WithATakenAlias_Returns409()
    {
        var body = new { url = "https://example.com", alias = "taken" };
        await _http.PostAsJsonAsync("/api/links", body);

        Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsJsonAsync("/api/links", body)).StatusCode);
    }

    [Fact]
    public async Task Visit_Redirects_AndCountsTheClick()
    {
        var link = await CreateLink();

        var res = await _http.GetAsync($"/r/{link.Code}");

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal("https://example.com/page", res.Headers.Location!.OriginalString);
        Assert.True(res.Headers.CacheControl!.NoStore);
        var detail = await _http.GetFromJsonAsync<LinkDetailDto>($"/api/links/{link.Id}");
        Assert.Equal(1, detail!.Link.Clicks);
    }

    [Fact]
    public async Task Visit_OnALinkThatIsOff_Returns410()
    {
        var link = await CreateLink();

        var off = await _http.PostAsJsonAsync($"/api/links/{link.Id}/enabled", new { enabled = false });

        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.Equal(HttpStatusCode.Gone, (await _http.GetAsync($"/r/{link.Code}")).StatusCode);
    }

    [Fact]
    public async Task Unknown_Returns404()
    {
        var on = new { enabled = true };

        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/r/nope")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/links/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.PostAsJsonAsync($"/api/links/{Guid.NewGuid()}/enabled", on)).StatusCode);
    }

    [Fact]
    public async Task SetEnabled_WithoutAValue_Returns400()
    {
        var link = await CreateLink();

        var res = await _http.PostAsJsonAsync($"/api/links/{link.Id}/enabled", new { });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Hub_PushesCreatedAndClickedEvents()
    {
        var created = new TaskCompletionSource<LinkDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var clicked = new TaskCompletionSource<LinkClickedMessage>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/links"), o =>
            {
                o.Transports = HttpTransportType.LongPolling; // TestServer has no real sockets
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();
        var link = default(LinkDto);
        hub.On<LinkDto>("LinkCreated", l => { if (l.Url.EndsWith("/hub")) created.TrySetResult(l); });
        hub.On<LinkClickedMessage>("LinkClicked", m => { if (m.LinkId == link?.Id) clicked.TrySetResult(m); });
        await hub.StartAsync();

        link = await CreateLink("https://example.com/hub");
        await _http.GetAsync($"/r/{link.Code}");

        var timeout = TimeSpan.FromSeconds(5);
        Assert.Equal(link.Id, (await created.Task.WaitAsync(timeout)).Id);
        Assert.Equal(1, (await clicked.Task.WaitAsync(timeout)).Clicks);
    }

    [Fact]
    public async Task Info_ReportsSimulatorOff()
    {
        var info = await _http.GetFromJsonAsync<InfoDto>("/api/info");

        Assert.False(info!.Simulator);
    }
}
