using Moq;
using Moq.Protected;
using Mythril.Data;
using System.Net;
using System.Text;

namespace Mythril.Tests;

[TestClass]
public class ContentLoaderTests
{
    [TestMethod]
    public async Task ContentLoader_LoadAllAsync_Works()
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        var dataDir = GetTestDataDir();
        var graphJson = File.ReadAllText(Path.Combine(dataDir, "content_graph.json"));

        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("data/content_graph.json")),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(graphJson, Encoding.UTF8, "application/json"),
            });

        var httpClient = new HttpClient(handlerMock.Object) { BaseAddress = new Uri("http://test.com/") };
        var content = new GameContent();
        var loader = new ContentLoader(content, httpClient);

        await loader.LoadAllAsync();

        Assert.IsNotEmpty(content.Items.All);
        Assert.IsNotEmpty(content.Quests.All);
        Assert.IsNotEmpty(content.StatAugments.ByKey);

        var recruit = content.Cadences.All.First(c => c.Name == "Recruit");
        var apprentice = content.Cadences.All.First(c => c.Name == "Apprentice");

        var recruitJStr = recruit.Abilities.First(a => a.Ability.Name == "J-Str");
        var apprenticeJStr = apprentice.Abilities.First(a => a.Ability.Name == "J-Str");

        Assert.HasCount(1, recruitJStr.Requirements);
        Assert.AreEqual("Iron Ore", recruitJStr.Requirements[0].Item.Name);
        Assert.AreEqual(10, recruitJStr.Requirements[0].Quantity);

        Assert.HasCount(2, apprenticeJStr.Requirements);
        Assert.AreEqual(10, apprenticeJStr.Requirements.First(r => r.Item.Name == "Iron Ore").Quantity);
        Assert.AreEqual(5, apprenticeJStr.Requirements.First(r => r.Item.Name == "Herb").Quantity);
    }

    private static string GetTestDataDir()
    {
        var rootDir = AppDomain.CurrentDomain.BaseDirectory;
        while (rootDir != null && !File.Exists(Path.Combine(rootDir, "Mythril.sln")))
        {
            rootDir = Path.GetDirectoryName(rootDir);
        }
        if (rootDir == null) throw new Exception("Could not find solution root.");
        return Path.Combine(rootDir, "Mythril.Blazor", "wwwroot", "data");
    }
}
