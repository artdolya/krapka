using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions.Handlers;
using KrapkaNet.Handling.Requests.Abstractions.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KrapkaNet.Handling.Requests.AspNetCore.Tests;

public class RequestEndpointTests
{
    [Fact]
    public async Task CollectionAndItemPostsShareAnAliasAndReadTheirIdsFromDifferentSources()
    {
        await using var app = await StartApp();
        using var client = app.GetTestClient();
        var clientId = Guid.NewGuid();
        var routeId = Guid.NewGuid();

        Assert.Equal("history", await client.GetStringAsync("/books?search=history"));
        using var create = await client.PostAsJsonAsync("/books", new { id = clientId, title = "First edition" });
        create.EnsureSuccessStatusCode();
        Assert.Equal(new CreateBook(clientId, "First edition"), await create.Content.ReadFromJsonAsync<CreateBook>());

        var item = $"/books/{routeId}";
        using var update = await client.PostAsJsonAsync(item, new { title = "Second edition" });
        update.EnsureSuccessStatusCode();
        Assert.Equal(new RenameBook(routeId, "Second edition"), await update.Content.ReadFromJsonAsync<RenameBook>());

        using var conflicting = await client.PostAsJsonAsync(item, new { BOOK_ID = clientId, title = "Third edition" });
        conflicting.EnsureSuccessStatusCode();
        Assert.Equal(new RenameBook(routeId, "Third edition"), await conflicting.Content.ReadFromJsonAsync<RenameBook>());

        using var get = await client.GetAsync(item);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);
    }

    [Fact]
    public async Task ARequestCanDeclareBothVerbsOnAnItemRoute()
    {
        await using var app = await StartApp();
        using var client = app.GetTestClient();
        var id = Guid.NewGuid();
        var item = $"/reviews/{id}";

        Assert.Equal(new Review(id, "query"), await client.GetFromJsonAsync<Review>($"{item}?text=query"));
        using var post = await client.PostAsJsonAsync(item, new { text = "body" });
        post.EnsureSuccessStatusCode();
        Assert.Equal(new Review(id, "body"), await post.Content.ReadFromJsonAsync<Review>());
    }

    [Theory]
    [InlineData("/reviews")]
    [InlineData("/reviews/invalid")]
    public async Task ItemRoutesRequireAGuidForEitherVerb(string path)
    {
        await using var app = await StartApp();
        using var client = app.GetTestClient();
        using var get = await client.GetAsync(path);
        using var post = await client.PostAsJsonAsync(path, new { id = Guid.NewGuid(), text = "body" });
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
    }

    [Theory]
    [InlineData("""{"title":42}""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("[]", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("{", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("""{"title":"book"}""", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task InvalidItemPostBodiesReturnClientErrors(string body, string mediaType, HttpStatusCode status)
    {
        await using var app = await StartApp();
        using var client = app.GetTestClient();
        using var content = new StringContent(body, Encoding.UTF8, mediaType);
        using var response = await client.PostAsync($"/books/{Guid.NewGuid()}", content);
        Assert.Equal(status, response.StatusCode);
    }

    private static async Task<WebApplication> StartApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<IHandlerContext>(_ => new RequestScope(Guid.NewGuid()));
        var app = builder.Build();
        app.MapRequests(typeof(RequestEndpointTests).Assembly);
        await app.StartAsync();
        return app;
    }

    private sealed record RequestScope(Guid RequestId) : IHandlerContext;
    private sealed record ListBooks(string Search) : IGetRequest;
    private sealed record CreateBook(Guid Id, string Title) : IPostRequest;
    private sealed record RenameBook([property: JsonPropertyName("book_id")] Guid Id, string Title)
        : IPostRequest, IByIdRequest;
    private sealed record Review(Guid Id, string Text) : IGetRequest, IPostRequest, IByIdRequest;

    [RequestAlias("books")]
    private sealed class BooksHandler : IRequestHandler<ListBooks, string>,
        IRequestHandler<CreateBook, CreateBook>, IRequestHandler<RenameBook, RenameBook>
    {
        public Task<string> Handle(IHandlerContext<ListBooks> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input.Search);

        public Task<CreateBook> Handle(IHandlerContext<CreateBook> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input);

        public Task<RenameBook> Handle(IHandlerContext<RenameBook> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input);
    }

    [RequestAlias("reviews")]
    private sealed class ReviewsHandler : IRequestHandler<Review, Review>
    {
        public Task<Review> Handle(IHandlerContext<Review> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input);
    }
}
