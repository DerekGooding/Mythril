using Moq;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class HeroNameTests : BunitTestBase
{
    private string[] Names => [.. ResourceManager.Characters.Select(ResourceManager.GetHeroName)];

    private string LastMessage()
    {
        var last = "";
        while (SnackbarService.TryDequeue(out var item)) last = item.Message;
        return last;
    }

    private static KeyValuePair<string, string?>[] To(string? first = null, string? second = null, string? third = null) =>
        [new("Protagonist", first), new("Wifu", second), new("Himbo", third)];

    [TestMethod]
    [DataRow("  Juniper ", "Juniper", DisplayName = "Spaces around it")]
    [DataRow("Old\r\n\t Tom", "Old Tom", DisplayName = "Line breaks and tabs")]
    [DataRow("Bartholomew the Third", "Bartholomew", DisplayName = "Too long, cut at a space")]
    [DataRow("Maximilianus", "Maximilianus", DisplayName = "Exactly the longest")]
    [DataRow("A\u202Eb\u200Bc\u0007", "Abc", DisplayName = "Invisible and direction characters")]
    [DataRow("Zoe\u0301", "Zoe\u0301", DisplayName = "An accent of its own")]
    [DataRow("Z\u0301\u0301\u0301\u0301\u0301o", "Z\u0301\u0301o", DisplayName = "A stack of accents")]
    [DataRow("🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉", "🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉🐉", DisplayName = "Emoji count as one character")]
    [DataRow("<b>Al</b>", "<b>Al</b>", DisplayName = "Markup is only text")]
    [DataRow(" \u200B ", "", DisplayName = "Nothing to see")]
    [DataRow(null, "", DisplayName = "Nothing")]
    public void Clean_LeavesANameThatCanBeShown(string? typed, string expected) => Assert.AreEqual(expected, HeroNames.Clean(typed));

    [TestMethod]
    public void Clean_DropsHalfACharacter() => Assert.AreEqual("Al", HeroNames.Clean("Al\uD83D"));

    [TestMethod]
    public void NewGame_HasStartingNames_AndAnEmptyNameBringsThemBack()
    {
        Assert.AreEqual("Ash, Rowan, Wren", string.Join(", ", Names));

        Assert.IsNull(ResourceManager.RenameHeroes([new("Wifu", "Juniper")]));
        Assert.AreEqual("Ash, Juniper, Wren", string.Join(", ", Names));

        Assert.IsNull(ResourceManager.RenameHeroes([new("Wifu", "  ")]));
        Assert.AreEqual("Ash, Rowan, Wren", string.Join(", ", Names));
        Assert.IsEmpty(GameStore.State.HeroNames);
    }

    [TestMethod]
    public void TwoHeroes_CannotShareAName_ButCanSwap()
    {
        Assert.AreEqual("Two heroes can't both be called rowan.", ResourceManager.RenameHeroes([new("Protagonist", "rowan"), new("Himbo", "Tom")]));
        Assert.AreEqual("Ash, Rowan, Wren", string.Join(", ", Names), "Nothing changes when one of the names can't be used.");

        Assert.IsNull(ResourceManager.RenameHeroes(To("Rowan", "Ash", "Wren")));
        Assert.AreEqual("Rowan, Ash, Wren", string.Join(", ", Names));

        // Rowan's own starting name is taken now.
        Assert.IsNotNull(ResourceManager.RenameHeroes([new("Wifu", "")]));
        Assert.AreEqual("Rowan, Ash, Wren", string.Join(", ", Names));
    }

    [TestMethod]
    public async Task RenamedHero_KeepsEverything_AndMessagesUseTheNewName()
    {
        var hero = ResourceManager.Characters[2];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        DashboardViewModel.HandleDrop(recruit, hero);

        Assert.IsTrue(await DashboardViewModel.RenameHeroesAsync([new(hero.Name, "Juniper")]));

        Assert.AreEqual(hero, ResourceManager.Characters[2], "The id stays, so saves and art still find the hero.");
        Assert.Contains(recruit, JunctionManager.CurrentlyAssigned(hero));
        DashboardViewModel.HandleDrop(recruit, hero);
        Assert.AreEqual("Juniper equipped Recruit", LastMessage());
        JSRuntimeMock.Verify(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()), Times.Once);

        Assert.IsFalse(await DashboardViewModel.RenameHeroesAsync([new(hero.Name, "Ash")]));
        Assert.AreEqual("Two heroes can't both be called Ash.", LastMessage());
    }
}
