using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.Services;

namespace Mythril.Tests;

[TestClass]
public class PanelFilterTests : BunitTestBase
{
    private static PanelFilters Open(string? stored, List<object?[]>? written = null)
    {
        var browser = new Mock<IJSInProcessRuntime>();
        browser.Setup(j => j.Invoke<string?>("localStorage.getItem", It.IsAny<object?[]>())).Returns(stored);
        browser.Setup(j => j.Invoke<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback((string _, object?[] args) => written?.Add(args));
        return new PanelFilters(browser.Object);
    }

    [TestMethod]
    public void Choices_AreStored_AndReadAgain()
    {
        var written = new List<object?[]>();
        var filters = Open(null, written);
        filters.Current = filters.Current with { HidesDoneCadences = true, Recipes = "Magic" };

        var later = Open((string)written.Single()[1]!);

        Assert.AreEqual(filters.Current, later.Current);
        Assert.IsTrue(later.Current.HidesDoneCadences);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("null")]
    [DataRow("{ broken")]
    public void WhatCannotBeRead_GivesTheUsualChoices(string stored) => Assert.AreEqual(new PanelFilters.Choices(), Open(stored).Current);

    [TestMethod]
    public void Panel_ThatIsOpenedAgain_KeepsItsFilters()
    {
        var first = RenderComponent<CadencePanel>(p => p.Add(x => x.UnlockedCadences, Cadences.All));
        first.Find("[data-testid='hide-done-abilities']").Click();

        var second = RenderComponent<CadencePanel>(p => p.Add(x => x.UnlockedCadences, Cadences.All));

        Assert.AreEqual("true", second.Find("[data-testid='hide-done-abilities']").GetAttribute("aria-pressed"));
        Assert.AreEqual("false", second.Find("[data-testid='hide-done-cadences']").GetAttribute("aria-pressed"));
    }
}
