using System.Net;
using FluentAssertions;
using JsonApiClient.Exceptions;
using JsonApiClient.Tests.Models;
using NSubstitute;
using RichardSzalay.MockHttp;

namespace JsonApiClient.Tests;

public class JsonApiAtomicOperationsClientTests
{
    private static HttpClient GetMockedHttpClient(string baseUrl, MockHttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri(baseUrl) };

    // ── ExecuteAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_With_Add_Returns_Results_On_200()
    {
        const string responseBody = """
            {
              "atomic:results": [
                {
                  "data": {
                    "type": "book",
                    "id": "10",
                    "attributes": { "title": "Created Book" }
                  }
                }
              ]
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.OK, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var results = await new JsonApiClient(factory)
            .Operations("api.books")
            .Add(new Book { Title = "Created Book" })
            .ExecuteAsync();

        results.Should().HaveCount(1);
        results[0].HasData.Should().BeTrue();

        var book = results[0].Deserialize<Book>();
        book.Should().NotBeNull();
        book!.Id.Should().Be(10);
        book.Title.Should().Be("Created Book");
    }

    [Fact]
    public async Task ExecuteAsync_With_Multiple_Operations_Returns_Correct_Count()
    {
        const string responseBody = """
            {
              "atomic:results": [
                {
                  "data": {
                    "type": "book",
                    "id": "1",
                    "attributes": { "title": "Updated" }
                  }
                },
                { "data": null }
              ]
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.OK, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var results = await new JsonApiClient(factory)
            .Operations("api.books")
            .Update(new Book { Id = 1, Title = "Updated" })
            .Remove<Book>(2)
            .ExecuteAsync();

        results.Should().HaveCount(2);
        results[0].HasData.Should().BeTrue();
        results[1].HasData.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_Returns_Empty_List_On_204()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var results = await new JsonApiClient(factory)
            .Operations("api.books")
            .Add(new Book { Title = "Some Book" })
            .ExecuteAsync();

        results.Should().BeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_Throws_When_No_Operations_Queued()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", new MockHttpMessageHandler()));

        var act = async () => await new JsonApiClient(factory)
            .Operations("api.books")
            .ExecuteAsync();

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No operations*");
    }

    [Fact]
    public async Task ExecuteAsync_Throws_On_Error_Response()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.UnprocessableEntity, "application/json", "{\"errors\":[]}");

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory)
            .Operations("api.books")
            .Add(new Book { Title = "Bad Book" })
            .ExecuteAsync();

        await act.Should().ThrowAsync<JsonApiHttpException>()
            .Where(ex => ex.StatusCode == 422);
    }

    [Fact]
    public async Task ExecuteAsync_Uses_Custom_Operations_Path()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/api/v1/operations")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory)
            .Operations("api.books")
            .Add(new Book { Title = "Book" })
            .ExecuteAsync("/api/v1/operations");

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Update_Includes_Entity_Id_In_Operation_Data()
    {
        const string responseBody = """
            {
              "atomic:results": [
                {
                  "data": {
                    "type": "book",
                    "id": "5",
                    "attributes": { "title": "Updated" }
                  }
                }
              ]
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.OK, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var results = await new JsonApiClient(factory)
            .Operations("api.books")
            .Update(new Book { Id = 5, Title = "Updated" })
            .ExecuteAsync();

        results.Should().HaveCount(1);
        results[0].HasData.Should().BeTrue();
        results[0].Deserialize<Book>()!.Id.Should().Be(5);
    }

    [Fact]
    public async Task AtomicOperationResult_Deserialize_Returns_Null_When_No_Data()
    {
        const string responseBody = """
            {
              "atomic:results": [
                { "data": null }
              ]
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/operations")
            .Respond(HttpStatusCode.OK, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var results = await new JsonApiClient(factory)
            .Operations("api.books")
            .Remove<Book>(1)
            .ExecuteAsync();

        results.Should().HaveCount(1);
        results[0].HasData.Should().BeFalse();
        results[0].Deserialize<Book>().Should().BeNull();
    }
}
