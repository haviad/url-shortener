using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace UrlShortener.Api.Hubs;

/// <summary>Methods the server can call on every connected browser.</summary>
public interface ILinkClient
{
    Task LinkCreated(LinkDto link);
    Task LinkChanged(LinkDto link);
    Task LinkClicked(LinkClickedMessage message);
}

/// <summary>Clients only listen. They change links through the HTTP API.</summary>
public sealed class LinkHub : Hub<ILinkClient>;

public sealed class SignalRLinkNotifier(IHubContext<LinkHub, ILinkClient> hub) : ILinkNotifier
{
    public Task LinkCreatedAsync(LinkDto link) => hub.Clients.All.LinkCreated(link);

    public Task LinkChangedAsync(LinkDto link) => hub.Clients.All.LinkChanged(link);

    public Task LinkClickedAsync(LinkClickedMessage message) => hub.Clients.All.LinkClicked(message);
}
