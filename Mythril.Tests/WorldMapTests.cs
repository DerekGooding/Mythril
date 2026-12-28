using System.Text.Json;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Rules for the positions of the locations on the map, all in art pixels.</summary>
[TestClass]
public class WorldMapTests
{
    // What a hero covers around their feet, with the progress bar and the name above them.
    private const int HeroHalfWidth = 14, HeroHeight = 50;
    // A name in the smallest view of the map, where a letter takes the most art pixels.
    private const int LetterWidth = 6, NameHeight = 12;
    // Two heroes who are this far apart, in either direction, don't hide each other. See CLEAR_X and CLEAR_Y in world.js.
    private const int ClearX = 32, ClearY = 30;
    private const int HalfALane = 7; // See LANE in world-map.js.
    private const int HalfARoad = 12;

    private static readonly GameContent _content = Load();
    private static List<(string Name, MapPlace Place)> Places => [.. _content.Locations.All.Select(l => (l.Name, l.Map!))];

    private static GameContent Load()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        return content;
    }

    private static void AssertNone(IEnumerable<string> problems) => Assert.IsEmpty(problems.ToList(), string.Join("; ", problems));

    private static IEnumerable<(int[] From, int[] To)> Pieces(MapPlace place) => place.Road.Zip(place.Road.Skip(1));

    [TestMethod]
    public void EveryLocation_HasAPlace_WithRoomForThreeHeroes()
    {
        AssertNone(_content.Locations.All.Where(l => l.Map is null).Select(l => l.Name));
        AssertNone(Places.Where(p => p.Place.At.Length != 2 || p.Place.Label.Length != 2 || p.Place.Props.Length == 0 || p.Place.Road.Any(c => c.Length != 2)
            || p.Place.Spots.Length != 3 || p.Place.Spots.Any(s => s.Length != 2)).Select(p => p.Name));
        AssertNone(from p in Places
                   from pair in new[] { (0, 1), (1, 2), (0, 2) }
                   where Math.Abs(p.Place.Spots[pair.Item1][0] - p.Place.Spots[pair.Item2][0]) < ClearX
                   select $"Heroes {pair} hide each other in {p.Name}");
    }

    [TestMethod]
    public void Roads_LeadAlongTheRoadsOfTheRules_WithoutSlopes()
    {
        var start = Places[0];
        Assert.HasCount(1, start.Place.Road);
        foreach (var (name, place) in Places.Skip(1))
        {
            // The rules have one road that leads to each place from nearer to the start.
            var from = _content.TravelRoutes.All.Where(r => r.To == name).Select(r => Places.Single(p => p.Name == r.From))
                .Where(p => p.Place.Road[^1].SequenceEqual(place.Road[0])).ToList();
            Assert.HasCount(1, from, name);
            Assert.IsTrue(Pieces(place).All(p => p.From[0] == p.To[0] != (p.From[1] == p.To[1])), $"{name} has a slope or an empty stretch.");
        }
        Assert.HasCount(Places.Count - 1, _content.TravelRoutes.All);
    }

    [TestMethod]
    public void Roads_StayClearOfTheHeroesWhoStandThere()
    {
        AssertNone(from standing in Places
                   from spot in standing.Place.Spots
                   from road in Places
                   from piece in Pieces(road.Place).Append((From: [road.Place.Spots.Min(s => s[0]), road.Place.Road[^1][1]], To: [road.Place.Spots.Max(s => s[0]), road.Place.Road[^1][1]]))
                   let x = Distance(spot[0], piece.From[0], piece.To[0]) - (piece.From[0] == piece.To[0] ? HalfALane : 0)
                   let y = Distance(spot[1], piece.From[1], piece.To[1]) - (piece.From[1] == piece.To[1] ? HalfALane : 0)
                   where x < ClearX && y < ClearY
                   select $"Heroes on the road to {road.Name} hide one in {standing.Name}");
    }

    [TestMethod]
    public void Names_CoverNoHeroesNoRoadsAndNoOtherNames()
    {
        var names = Places.Select(p => (p.Name, Box: (Left: p.Place.Label[0] - p.Name.Length * LetterWidth / 2, Top: p.Place.Label[1] - NameHeight,
            Right: p.Place.Label[0] + p.Name.Length * LetterWidth / 2, Bottom: p.Place.Label[1]))).ToList();
        AssertNone(from n in names
                   from p in Places
                   from spot in p.Place.Spots
                   where Overlap(n.Box, (spot[0] - HeroHalfWidth, spot[1] - (n.Name == p.Name ? HeroHeight - 14 : HeroHeight), spot[0] + HeroHalfWidth, spot[1]))
                   select $"{n.Name} covers a hero in {p.Name}");
        AssertNone(from n in names
                   from p in Places
                   from piece in Pieces(p.Place)
                   where Overlap(n.Box, (Math.Min(piece.From[0], piece.To[0]) - HalfARoad, Math.Min(piece.From[1], piece.To[1]) - HalfARoad,
                       Math.Max(piece.From[0], piece.To[0]) + HalfARoad, Math.Max(piece.From[1], piece.To[1]) + HalfARoad))
                   select $"{n.Name} covers the road to {p.Name}");
        AssertNone(from a in names from b in names where string.CompareOrdinal(a.Name, b.Name) < 0 && Overlap(a.Box, b.Box) select $"{a.Name} and {b.Name} overlap");
    }

    [TestMethod]
    public void Props_HaveArtOrAStandIn()
    {
        var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoPaths.WwwRoot, "assets", "world", "manifest.json"))).RootElement;
        var standIns = File.ReadAllText(Path.Combine(RepoPaths.WwwRoot, "js", "world-standins.js"));
        AssertNone(Places.SelectMany(p => p.Place.Props).SelectMany(p => new[] { p.Name, p.Before ?? p.Name }).Distinct()
            .Where(name => !manifest.GetProperty("sprites").TryGetProperty(name, out _) && !manifest.GetProperty("sheets").TryGetProperty(name, out _)
                && !standIns.Contains($"    {name}(") && name != "pool")); // The pool is water, which is part of the ground.
    }

    private static int Distance(int n, int a, int b) => Math.Max(0, Math.Max(Math.Min(a, b) - n, n - Math.Max(a, b)));

    private static bool Overlap((int Left, int Top, int Right, int Bottom) a, (int Left, int Top, int Right, int Bottom) b) =>
        a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;
}
