using UrlShortener.Api.Domain;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Endpoints;

public static class LinkEndpoints
{
    public static void MapLinkEndpoints(this IEndpointRouteBuilder app)
    {
        var links = app.MapGroup("/api/links");

        links.MapGet("/", async (LinkService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListAsync(ct)));

        links.MapGet("/{id:guid}", async (Guid id, LinkService service, CancellationToken ct) =>
            await service.GetAsync(id, ct) is { } detail
                ? Results.Ok(detail)
                : Results.NotFound());

        links.MapPost("/", async (CreateLinkRequest request, LinkService service, CancellationToken ct) =>
        {
            var link = await service.CreateAsync(request, ct);
            return Results.Created($"/api/links/{link.Id}", link);
        });

        links.MapPost("/{id:guid}/enabled",
            async (Guid id, SetEnabledRequest request, LinkService service, CancellationToken ct) =>
            {
                var enabled = request.Enabled ?? throw new DomainException("Enabled must be true or false.");
                return await service.SetEnabledAsync(id, enabled, ct) is { } link
                    ? Results.Ok(link)
                    : Results.NotFound();
            });

        // 302, not 301: a browser that caches the redirect would hide later clicks.
        app.MapGet("/r/{code}", async (string code, HttpContext http, LinkService service, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var url = await service.VisitAsync(code, http.Request.Headers.Referer, ct);
            return url is null ? Results.NotFound() : Results.Redirect(url);
        });
    }
}
