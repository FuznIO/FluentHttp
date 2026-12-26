using System.Net;
using System.Web;
using Fuzn.FluentHttp.TestApi.Models;
using Fuzn.FluentHttp.Testing;
using Fuzn.TestFuzn;

namespace Fuzn.FluentHttp.Tests.Mock;

/// <summary>
/// Verifies response bodies that are built from the incoming request (no TestApi).
/// </summary>
[TestClass]
public class MockHandlerContentFactoryTests : Test
{
    [Test]
    public async Task RespondWithContent_Factory_BuildsContentFromQuery()
    {
        await Scenario()
            .Step("The answer depends on the query string", async _ =>
            {
                var handler = new MockHttpHandler();
                var enabledIds = new HashSet<int> { 1 };
                handler.WhenGet("/toggles").RespondWithContent(request =>
                {
                    var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
                    var id = int.Parse(query["id"]!);

                    return new Toggle { Enabled = enabledIds.Contains(id) };
                });
                var client = handler.CreateClient("https://api.example.com/");

                var first = await client.Url("/toggles?id=1").Get<Toggle>();
                var second = await client.Url("/toggles?id=2").Get<Toggle>();
                enabledIds.Add(2);
                var third = await client.Url("/toggles?id=2").Get<Toggle>();

                Assert.AreEqual("application/json", first.ContentType);
                Assert.IsTrue(first.Data!.Enabled);
                Assert.IsFalse(second.Data!.Enabled);
                Assert.IsTrue(third.Data!.Enabled);
            })
            .Run();
    }

    [Test]
    public async Task RespondWithContent_Factory_CanReadRequestBody()
    {
        await Scenario()
            .Step("The answer depends on the request body, without async code", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenPost("/persons").RespondWithContent(
                    request => new PersonDto { Id = 7, Name = request.ContentAs<PersonDto>()!.Name },
                    statusCode: HttpStatusCode.Created);
                var client = handler.CreateClient("https://api.example.com/");

                var response = await client.Url("/persons").WithContent(new PersonDto { Name = "Jane" }).Post<PersonDto>();

                Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
                Assert.AreEqual(7, response.Data!.Id);
                Assert.AreEqual("Jane", response.Data.Name);
            })
            .Run();
    }

    [Test]
    public async Task RespondWithContent_AsyncFactory_SerializesResultAndNotTask()
    {
        await Scenario()
            .Step("The awaited result is serialized for async lambdas and task-returning methods", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenGet("/lambda").RespondWithContent(async request =>
                {
                    await Task.Yield();
                    return new Toggle { Enabled = request.Query.ContainsKey("on") };
                });
                handler.WhenGet("/method").RespondWithContent(request => LoadToggle(request));
                var client = handler.CreateClient("https://api.example.com/");

                Assert.AreEqual("{\"enabled\":true}", (await client.Url("/lambda?on=1").Get()).Content);
                Assert.AreEqual("{\"enabled\":true}", (await client.Url("/method?on=1").Get()).Content);
            })
            .Run();
    }

    [Test]
    public async Task RespondWithContent_AsyncFactoryWithToken_ReceivesCancellation()
    {
        await Scenario()
            .Step("Cancelling the request cancels the factory", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenGet("/slow").RespondWithContent(async (request, ct) =>
                {
                    await Task.Delay(Timeout.Infinite, ct);
                    return new Toggle();
                });
                var client = handler.CreateClient("https://api.example.com/");
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

                await Assert.ThrowsAsync<OperationCanceledException>(() => client.Url("/slow").Get(cts.Token));
            })
            .Run();
    }

    [Test]
    public async Task RespondWithContent_Factory_StringIsSentAsIs_WithContentType()
    {
        await Scenario()
            .Step("A string from the factory is not serialized", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenGet("/feed").RespondWithContent(request => $"<id>{request.Query["id"].Single()}</id>", "application/xml");
                var client = handler.CreateClient("https://api.example.com/");

                var response = await client.Url("/feed?id=5").Get();

                Assert.AreEqual("application/xml", response.ContentType);
                Assert.AreEqual("<id>5</id>", response.Content);
            })
            .Run();
    }

    [Test]
    public async Task RespondWithContent_FactoryReturnsNull_ThrowsClearError()
    {
        await Scenario()
            .Step("Null from the factory is reported as a setup mistake", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenGet("/toggles").RespondWithContent(Toggle (request) => null!);
                var client = handler.CreateClient("https://api.example.com/");

                var exception = await Assert.ThrowsAsync<MockHttpException>(() => client.Url("/toggles").Get());

                StringAssert.Contains(exception.Message, "returned null");
            })
            .Run();
    }

    [Test]
    public async Task ThenRespondWithContent_Factories_AdvanceThroughSequence()
    {
        await Scenario()
            .Step("Each factory form works in a sequence, and the last one repeats", async _ =>
            {
                var handler = new MockHttpHandler();
                handler.WhenGet("/toggles")
                    .RespondWithContent("start")
                    .ThenRespondWithContent(request => "sync")
                    .ThenRespondWithContent(async request => { await Task.Yield(); return "async"; })
                    .ThenRespondWithContent(async (request, ct) => { await Task.Yield(); return request.Query["n"].Single(); });
                var client = handler.CreateClient("https://api.example.com/");

                var contents = new List<string>();
                for (var n = 1; n <= 5; n++)
                    contents.Add((await client.Url($"/toggles?n={n}").Get()).Content);

                CollectionAssert.AreEqual(new[] { "start", "sync", "async", "4", "5" }, contents);
            })
            .Run();
    }

    private static async Task<Toggle> LoadToggle(CapturedRequest request)
    {
        await Task.Yield();
        return new Toggle { Enabled = request.Query.ContainsKey("on") };
    }

    private sealed class Toggle
    {
        public bool Enabled { get; set; }
    }
}
