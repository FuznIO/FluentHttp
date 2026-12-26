using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using Fuzn.FluentHttp.Testing;
using Fuzn.TestFuzn;

namespace Fuzn.FluentHttp.Tests.Mock;

/// <summary>
/// Verifies that <see cref="FluentHttpHeaders"/> gives access to both response and content headers (no TestApi).
/// </summary>
[TestClass]
public class MockResponseHeadersTests : Test
{
    [Test]
    public async Task Headers_ReadsContentHeader_ByEveryLookup()
    {
        await Scenario()
            .Step("Expires is found by every lookup, in any letter case", async _ =>
            {
                using var response = await Send(CreateNoCacheResponse());

                Assert.AreEqual("0", response.Headers.GetValues("Expires").Single());
                Assert.AreEqual("0", response.Headers["expires"].Single());
                Assert.IsTrue(response.Headers.TryGetValues("EXPIRES", out var values));
                Assert.AreEqual("0", values.Single());
                Assert.IsTrue(response.Headers.Contains("Expires"));
            })
            .Run();
    }

    [Test]
    public async Task Headers_ReadsResponseHeader_ByEveryLookup()
    {
        await Scenario()
            .Step("Pragma is found by every lookup, in any letter case", async _ =>
            {
                using var response = await Send(CreateNoCacheResponse());

                Assert.AreEqual("no-cache", response.Headers.GetValues("Pragma").Single());
                Assert.AreEqual("no-cache", response.Headers["pragma"].Single());
                Assert.IsTrue(response.Headers.TryGetValues("PRAGMA", out var values));
                Assert.AreEqual("no-cache", values.Single());
                Assert.IsTrue(response.Headers.Contains("Pragma"));
            })
            .Run();
    }

    [Test]
    public async Task Headers_MissingHeader_IsReportedAsMissing()
    {
        await Scenario()
            .Step("Missing response, content and custom headers are handled the same way", async _ =>
            {
                using var response = await Send(new HttpResponseMessage(HttpStatusCode.OK));

                foreach (var name in new[] { "Location", "Expires", "X-Missing" })
                {
                    Assert.IsFalse(response.Headers.Contains(name));
                    Assert.IsFalse(response.Headers.TryGetValues(name, out var values));
                    Assert.IsNull(values);
                    Assert.ThrowsExactly<InvalidOperationException>(() => response.Headers.GetValues(name));
                    Assert.ThrowsExactly<KeyNotFoundException>(() => response.Headers[name]);
                }
            })
            .Run();
    }

    [Test]
    public async Task Headers_Enumeration_ContainsEachHeaderOnce()
    {
        await Scenario()
            .Step("All headers are listed once", async _ =>
            {
                using var response = await Send(CreateNoCacheResponse());

                var names = response.Headers.Select(h => h.Key).ToList();

                CollectionAssert.IsSubsetOf(new[] { "Cache-Control", "Pragma", "Expires", "Content-Type" }, names);
                CollectionAssert.AllItemsAreUnique(names);
            })
            .Run();
    }

    [Test]
    public async Task Headers_CustomHeaderInBothCollections_IsMerged()
    {
        await Scenario()
            .Step("Values from both .NET collections are returned", async _ =>
            {
                var message = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") };
                message.Headers.Add("X-Custom", "response");
                message.Content.Headers.Add("X-Custom", "content");
                using var response = await Send(message);

                string[] expected = ["response", "content"];
                CollectionAssert.AreEqual(expected, response.Headers["X-Custom"]);
                CollectionAssert.AreEqual(expected, response.Headers.Single(h => h.Key == "X-Custom").Value.ToArray());
            })
            .Run();
    }

    [Test]
    public async Task Headers_TypedProperties_ReadFromBothCollections()
    {
        await Scenario()
            .Step("Typed properties give parsed values", async _ =>
            {
                var lastModified = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
                var message = CreateNoCacheResponse();
                message.Headers.Location = new Uri("https://api.example.com/items/1");
                message.Content.Headers.LastModified = lastModified;
                using var response = await Send(message);

                Assert.IsTrue(response.Headers.CacheControl!.NoStore);
                Assert.AreEqual("https://api.example.com/items/1", response.Headers.Location!.ToString());
                Assert.AreEqual("text/plain", response.Headers.ContentType!.MediaType);
                Assert.AreEqual(lastModified, response.Headers.LastModified);
                Assert.AreEqual(DateTimeOffset.MinValue, response.Headers.Expires);
            })
            .Run();
    }

    [Test]
    public async Task Headers_TypedResponse_And_StreamResponse_IncludeContentHeaders()
    {
        await Scenario()
            .Step("Expires is in Headers for every response type", async _ =>
            {
                var client = CreateClient(CreateNoCacheResponse());

                using var typed = await client.Url("/data").Get<string>();
                await using var stream = await client.Url("/data").GetStream();

                Assert.AreEqual("0", typed.Headers["Expires"].Single());
                Assert.AreEqual("0", stream.Headers["Expires"].Single());
            })
            .Run();
    }

    [Test]
    public async Task ToString_ListsAllHeadersTogether()
    {
        await Scenario()
            .Step("Both kinds of headers are printed under one title", async _ =>
            {
                using var response = await Send(CreateNoCacheResponse());

                var text = response.ToString();

                StringAssert.Contains(text, "  Pragma: no-cache");
                StringAssert.Contains(text, "  Expires: 0");
                Assert.IsFalse(text.Contains("Content Headers:"));
                StringAssert.Contains(response.Headers.ToString(), "Expires: 0");
            })
            .Run();
    }

    [Test]
    public async Task Headers_HasEveryTypedPropertyOfTheDotNetTypes()
    {
        await Scenario()
            .Step("Compare typed properties with the .NET header types", _ =>
            {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                var expected = typeof(HttpResponseHeaders).GetProperties(flags)
                    .Concat(typeof(HttpContentHeaders).GetProperties(flags));

                foreach (var property in expected)
                    Assert.AreEqual(property.PropertyType, typeof(FluentHttpHeaders).GetProperty(property.Name)?.PropertyType, property.Name);

                return Task.CompletedTask;
            })
            .Run();
    }

    private static HttpResponseMessage CreateNoCacheResponse()
    {
        var message = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") };
        message.Headers.TryAddWithoutValidation("Cache-Control", "no-cache, no-store, must-revalidate");
        message.Headers.TryAddWithoutValidation("Pragma", "no-cache");
        message.Content.Headers.TryAddWithoutValidation("Expires", "0");
        return message;
    }

    private static HttpClient CreateClient(HttpResponseMessage message)
    {
        var handler = new MockHttpHandler();
        handler.WhenGet("/data").RespondWith(message);
        return handler.CreateClient("https://api.example.com/");
    }

    private static Task<FluentHttpResponse> Send(HttpResponseMessage message) =>
        CreateClient(message).Url("/data").Get();
}
