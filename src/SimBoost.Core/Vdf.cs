using System.Text;

namespace SimBoost.Core;

/// <summary>Formato testuale di Valve (libraryfolders.vdf, appmanifest_*.acf).</summary>
public sealed class Vdf
{
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Vdf> _children = new(StringComparer.OrdinalIgnoreCase);

    public string? Value(string key) => _values.GetValueOrDefault(key);
    public Vdf? Child(string key) => _children.GetValueOrDefault(key);
    public IEnumerable<Vdf> Children => _children.Values;

    public static Vdf Parse(string text)
    {
        var position = 0;
        return ParseBlock(text, ref position, nested: false);
    }

    private static Vdf ParseBlock(string text, ref int position, bool nested)
    {
        var block = new Vdf();
        while (true)
        {
            var key = Next(text, ref position);
            if (key is null) return nested ? throw new FormatException("Blocco non chiuso") : block;
            if (key is { Text: "}", Quoted: false }) return block;

            var value = Next(text, ref position) ?? throw new FormatException("Valore mancante");
            if (value is { Text: "{", Quoted: false })
                block._children[key.Value.Text] = ParseBlock(text, ref position, nested: true);
            else
                block._values[key.Value.Text] = value.Text;
        }
    }

    private static (string Text, bool Quoted)? Next(string text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position])) position++;
        if (position >= text.Length) return null;
        var first = text[position++];
        if (first is '{' or '}') return (first.ToString(), false);
        if (first != '"') throw new FormatException($"Carattere inatteso: {first}");

        var result = new StringBuilder();
        while (position < text.Length)
        {
            var c = text[position++];
            if (c == '"') return (result.ToString(), true);
            if (c == '\\' && position < text.Length) c = text[position++];
            result.Append(c);
        }
        throw new FormatException("Testo non chiuso");
    }
}
