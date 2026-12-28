using System.Collections.Frozen;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Mythril.Blazor.World;

/// <summary>The small pictures of the panels, drawn in rows of letters. Each letter is a colour, "o" is the colour of the text, and "." is nothing.</summary>
public static class PixelIcons
{
    private static readonly Dictionary<char, string> _colours = new()
    {
        ['k'] = "#0c0b12",
        ['w'] = "#f2f0e6",
        ['s'] = "#cfcfe0",
        ['d'] = "#8a8aa8",
        ['e'] = "#47466b",
        ['y'] = "#ffd166",
        ['g'] = "#d49b38",
        ['b'] = "#976237",
        ['n'] = "#5c3a2a",
        ['r'] = "#cf5959",
        ['R'] = "#ff8a8a",
        ['v'] = "#a8c983",
        ['V'] = "#5e7f4b",
        ['o'] = "currentColor",
    };

    private static readonly FrozenDictionary<string, Icon> _icons = new Dictionary<string, string>
    {
        ["locations"] = """
            ................
            .....kkkkkk.....
            ....krrrrrrk....
            ...krrRrrrrrk...
            ...krRkkkkrrk...
            ...krrkwwkrrk...
            ...krrkwwkrrk...
            ...krrkkkkrrk...
            ....krrrrrrk....
            .....krrrrk.....
            ..kkk.krrk.kkk..
            .kvvvk.kk.kvvvk.
            .kvvvvkkkkvvvvk.
            .kVvvvvvvvvvvVk.
            ..kVVVVVVVVVVk..
            ...kkkkkkkkkk...
            """,
        ["inventory"] = """
            ................
            .....kkkkkk.....
            ....kbkkkkbk....
            ...kkkkkkkkkk...
            ..kggggggggggk..
            .kgybbbbbbbbygk.
            .kgbbbbbbbbbbgk.
            .kkkkkkkkkkkkkk.
            .kbbbbkyykbbbbk.
            .kbbbbkyykbbbbk.
            .kbnbbkkkkbbnbk.
            .kbnbbbbbbbbnbk.
            .kbnbbbbbbbbnbk.
            .knnnnnnnnnnnnk.
            ..kkkkkkkkkkkk..
            ................
            """,
        ["cadences"] = """
            ................
            ......kkkkkkkk..
            .....kyyyyyyyk..
            .....kykkkkkyk..
            .....kyk...kyk..
            .....kykkkkkyk..
            .....kyyyyyyyk..
            .....kykkkkkyk..
            .....kyk...kyk..
            .....kyk.kkkyk..
            ..kkkkyk.kggyk..
            .kgggyyk.kgggk..
            .kgggggk.kkgkk..
            .kbggbk...kkk...
            ..kkkk..........
            ................
            """,
        ["workshop"] = """
            ................
            ..........kkkk..
            .........kssddk.
            ........ksssdk..
            .........kdnk...
            ........knkk....
            .......knk......
            .kkkkkkkkkkkkkk.
            .ksssssssssssdk.
            ..kkkdddddddkk..
            .....kdddddk....
            ......kdddk.....
            .....kdddddk....
            ....kdddddddk...
            ....keeeeeeek...
            ....kkkkkkkkk...
            """,
        ["menu"] = """
            ................
            ..kkkkkkkkkkkk..
            .kbbbbbbbbbbbbk.
            .kbsssssssssskk.
            .kbswwwwwwwwsk..
            .kbswddddddwsk..
            .kbswwwwwwwwsk..
            .kbswddddddwsk..
            .kbswwwwwwwwsk..
            .kbswddddwwwsk..
            .kbswwwwwwwwsk..
            .kbsssssssssskk.
            .kbbbbbbbbbbbbk.
            ..kkkkkkkkkkkk..
            ................
            ................
            """,
        ["new"] = """
            ..kk..
            .kyyk.
            kywyyk
            kyyygk
            .kygk.
            ..kk..
            """,
        ["back"] = """
            ...o
            ..oo
            .oo.
            oo..
            .oo.
            ..oo
            ...o
            """,
        ["next"] = """
            oo..
            .oo.
            ..oo
            .oo.
            oo..
            """,
        ["down"] = """
            oo...oo
            .oo.oo.
            ..ooo..
            ...o...
            """,
        ["up"] = """
            ...o...
            ..ooo..
            .oo.oo.
            oo...oo
            """,
        ["pin"] = """
            ..ooooo..
            ...ooo...
            ...ooo...
            ...ooo...
            ..ooooo..
            .ooooooo.
            .ooooooo.
            ....o....
            ....o....
            ....o....
            ....o....
            """,
        ["grip"] = """
            oo.oo
            oo.oo
            .....
            oo.oo
            oo.oo
            .....
            oo.oo
            oo.oo
            """,
        ["tick"] = """
            ......o
            .....oo
            o...oo.
            oo.oo..
            .ooo...
            ..o....
            """,
        ["box"] = """
            .oooooo.
            o......o
            o......o
            o......o
            o......o
            o......o
            o......o
            .oooooo.
            """,
        ["box-on"] = """
            .oooooo.
            o......o
            o....y.o
            o...yy.o
            oy.yy..o
            oyyy...o
            o.y....o
            .oooooo.
            """,
        ["box-missing"] = """
            .oooooo.
            o......o
            o.o..o.o
            o..oo..o
            o..oo..o
            o.o..o.o
            o......o
            .oooooo.
            """,
        ["spark"] = """
            .....y.....
            .....y.....
            ....yyy....
            ..yyywyyy..
            ....yyy....
            .....y.....
            .....y.....
            """,
        ["lock"] = """
            ..oooo..
            .o....o.
            .o....o.
            oooooooo
            ooo..ooo
            ooo..ooo
            oooooooo
            """,
        ["star"] = """
            ....o....
            ....o....
            ...ooo...
            ooooooooo
            .ooooooo.
            ..ooooo..
            ..ooooo..
            .ooo.ooo.
            .o.....o.
            """,
        ["star-empty"] = """
            ....o....
            ....o....
            ...o.o...
            oooo.oooo
            .o.....o.
            ..o...o..
            ..o.o.o..
            .oo.o.oo.
            .o.....o.
            """,
        ["arrow"] = """
            ...o...
            ...oo..
            oooooo.
            ooooooo
            oooooo.
            ...oo..
            ...o...
            """,
        ["search"] = """
            .oooo...
            o....o..
            o....o..
            o....o..
            .oooo...
            ....oo..
            .....oo.
            ......o.
            """,
        ["journal"] = """
            .oooo.oooo.
            o....o....o
            o.oo.o.oo.o
            o....o....o
            o.oo.o.oo.o
            o....o....o
            o.oo.o.oo.o
            o....o....o
            .oooo.oooo.
            """,
        ["help"] = """
            ..ooooo..
            .oo...oo.
            ......oo.
            ....ooo..
            ....oo...
            .........
            ....oo...
            ....oo...
            """,
        ["mail"] = """
            ooooooooooo
            oo.......oo
            o.oo...oo.o
            o...ooo...o
            o.........o
            o.........o
            ooooooooooo
            """,
        ["phone"] = """
            oooooo
            o....o
            o....o
            o....o
            o....o
            o....o
            oooooo
            oo..oo
            oooooo
            """,
        ["warn"] = """
            .....o.....
            ....ooo....
            ....o.o....
            ...oo.oo...
            ...oo.oo...
            ..ooo.ooo..
            ..ooooooo..
            .oooo.oooo.
            ooooooooooo
            """,
        ["screen"] = """
            ooooooooo
            o.......o
            o.......o
            o.......o
            ooooooooo
            ....o....
            ..ooooo..
            """,
        ["unknown"] = """
            .kkkkkkkkkkkkkk.
            keeeeeeeeeeeeeek
            kekkkkkkkkkkkkek
            kekkkkddddkkkkek
            kekkkddkkddkkkek
            kekkkkkkkddkkkek
            kekkkkkkddkkkkek
            kekkkkkddkkkkkek
            kekkkkkddkkkkkek
            kekkkkkkkkkkkkek
            kekkkkkddkkkkkek
            kekkkkkddkkkkkek
            kekkkkkkkkkkkkek
            keeeeeeeeeeeeeek
            .kkkkkkkkkkkkkk.
            """,
        ["close"] = """
            oo...oo
            .oo.oo.
            ..ooo..
            ...o...
            ..ooo..
            .oo.oo.
            oo...oo
            """,
        ["bolt"] = """
            ...ooo.
            ..ooo..
            .ooo...
            ooooooo
            ...ooo.
            ..ooo..
            .oo....
            o......
            """,
        ["swords"] = """
            oo.....oo
            ooo...ooo
            .ooo.ooo.
            ..ooooo..
            ...ooo...
            o.ooooo.o
            .ooo.ooo.
            .oo...oo.
            o..o.o..o
            """,
        ["ending"] = """
            ................
            ...........kkkk.
            ....kkkk...kddk.
            ...krrrrkkkkddk.
            ..krrrrrrrrkddk.
            .krrRrrrrrrrkkk.
            krrrrrrrrrrrrrk.
            kkkkkkkkkkkkkkk.
            .kbbbbkkkbbbbk..
            .knnnkggyknnnk..
            .kbbkgywygkbbk..
            .knnkywwwyknnk..
            .kbbkywwwykbbk..
            .knnkywwwyknnk..
            .kkkkkkkkkkkkk..
            ................
            """,
    }.ToFrozenDictionary(i => i.Key, i => Draw(i.Value));

    /// <param name="Shapes">What goes into an svg element: a path for each colour.</param>
    public sealed record Icon(int Width, int Height, MarkupString Shapes);

    public static Icon Get(string name) => _icons[name];

    private static Icon Draw(string drawing)
    {
        var rows = drawing.ReplaceLineEndings("\n").Split('\n');
        var shapes = new StringBuilder();
        foreach (var colour in drawing.Where(c => c is 'o' || _colours.ContainsKey(c)).Distinct())
        {
            shapes.Append($"<path fill=\"{(colour == 'o' ? "currentColor" : _colours[colour])}\" d=\"");
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows[y].Length; x++)
                {
                    var from = x;
                    while (x < rows[y].Length && rows[y][x] == colour) x++;
                    if (x > from) shapes.Append($"M{from} {y}h{x - from}v1H{from}z");
                }
            }
            shapes.Append("\"/>");
        }
        return new Icon(rows.Max(r => r.Length), rows.Length, new MarkupString(shapes.ToString()));
    }
}
