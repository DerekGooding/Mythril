using Mythril.Blazor.World;

namespace Mythril.Tests;

[TestClass]
public class WorldTrailTests
{
    private static readonly WorldView _locations = new(WorldPanel.Locations), _cadences = new(WorldPanel.Cadences), _menu = new(WorldPanel.Menu),
        _journal = new(WorldPanel.Journal), _forest = new(WorldPanel.Location, "Forest"), _ash = new(WorldPanel.Hero, "Ash"), _wren = new(WorldPanel.Hero, "Wren");

    private static WorldView[] Visit(params WorldView[] views) =>
        [.. views.Aggregate((IReadOnlyList<WorldView>)[], WorldTrail.Open)];

    [TestMethod]
    public void Trail_RemembersWhatWasOpenedFromWhat()
    {
        CollectionAssert.AreEqual(new[] { _locations, _forest, _ash }, Visit(_locations, _forest, _ash));
        CollectionAssert.AreEqual(new[] { _cadences, _ash }, Visit(_cadences, _ash));
        CollectionAssert.AreEqual(new[] { _menu, _journal }, Visit(_menu, _journal));
    }

    [TestMethod]
    public void Trail_StartsAnew_ForWhatIsOpenedFromTheMapOrTheTabs()
    {
        CollectionAssert.AreEqual(new[] { _forest }, Visit(_cadences, _forest), "The map is beside the panel, so a place can be opened there.");
        CollectionAssert.AreEqual(new[] { _cadences }, Visit(_locations, _forest, _ash, _cadences));
        Assert.IsEmpty(Visit(_locations, _forest, new(WorldPanel.None)));
    }

    [TestMethod]
    public void AnotherHero_ReplacesTheFirst() => CollectionAssert.AreEqual(new[] { _forest, _wren }, Visit(_forest, _ash, _wren));

    [TestMethod]
    public void Back_LeadsToTheMapInTheEnd()
    {
        CollectionAssert.AreEqual(new[] { _locations }, WorldTrail.Back(Visit(_locations, _forest)).ToArray());
        Assert.IsEmpty(WorldTrail.Back(Visit(_forest)));
        Assert.IsEmpty(WorldTrail.Back([]));
    }
}
