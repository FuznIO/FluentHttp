namespace Fuzn.FluentHttp.Tests.Live;
using Fuzn.TestFuzn;

[TestClass]
public class ResponsePropertiesTests : Test
{
    [Test]
    public async Task Response_Headers_AreAccessible()
    {
        await Scenario()
            .Step("Access response headers", async _ =>
            {
                var client = SuiteData.HttpClientFactory.CreateClient();

                var response = await client.Url("/api/response/json").Get();

                Assert.IsTrue(response.IsSuccessful);
                Assert.IsNotNull(response.Headers);
            })
            .Run();
    }

    [Test]
    public async Task Response_Headers_IncludeContentHeaders()
    {
        await Scenario()
            .Step("Access content headers through Headers", async _ =>
            {
                var client = SuiteData.HttpClientFactory.CreateClient();

                var response = await client.Url("/api/response/json").Get();

                Assert.IsTrue(response.IsSuccessful);
                Assert.AreEqual("application/json", response.Headers.ContentType?.MediaType);
                Assert.IsTrue(response.Headers.Contains("Content-Type"));
            })
            .Run();
    }

    [Test]
    public async Task Response_Headers_IncludeExpires_WhenServerDisablesCaching()
    {
        await Scenario()
            .Step("Read all no-cache headers from Headers", async _ =>
            {
                var client = SuiteData.HttpClientFactory.CreateClient();

                var response = await client.Url("/api/headers/no-cache").Get();

                Assert.IsTrue(response.IsSuccessful);
                Assert.IsTrue(response.Headers.GetValues("Cache-Control").Any(v => v.Contains("no-store")));
                Assert.IsTrue(response.Headers.GetValues("Pragma").Contains("no-cache"));
                Assert.AreEqual("0", response.Headers.GetValues("Expires").Single());
            })
            .Run();
    }

    [Test]
    public async Task Response_InnerResponse_IsAccessible()
    {
        await Scenario()
            .Step("Access inner HttpResponseMessage", async _ =>
            {
                var client = SuiteData.HttpClientFactory.CreateClient();

                var response = await client.Url("/api/response/json").Get();

                Assert.IsTrue(response.IsSuccessful);
                Assert.IsNotNull(response.InnerResponse);
                Assert.IsTrue(response.InnerResponse.IsSuccessStatusCode);
            })
            .Run();
    }

    [Test]
    public async Task Response_ToString_ContainsResponseInfo()
    {
        await Scenario()
            .Step("Access response string representation", async _ =>
            {
                var client = SuiteData.HttpClientFactory.CreateClient();

                var response = await client.Url("/api/response/json").Get();

                Assert.IsTrue(response.IsSuccessful);
                var responseString = response.ToString();
                Assert.IsNotNull(responseString);
                Assert.IsGreaterThan(0, responseString.Length);
            })
            .Run();
    }
}
