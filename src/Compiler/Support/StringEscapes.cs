namespace Compiler.Support;

public static class StringEscapes
{
    private static readonly Dictionary<char, char> CharacterByEscape = new()
    {
        ['"'] = '"',
        ['\\'] = '\\',
        ['n'] = '\n',
        ['t'] = '\t',
        ['r'] = '\r'
    };

    private static readonly Dictionary<char, char> EscapeByCharacter =
        CharacterByEscape.ToDictionary(escape => escape.Value, escape => escape.Key);

    public static bool TryUnescape(char escape, out char character) =>
        CharacterByEscape.TryGetValue(escape, out character);

    public static string Escape(string value) =>
        string.Concat(value.Select(character =>
            EscapeByCharacter.TryGetValue(character, out var escape) ? $"\\{escape}" : character.ToString()
        ));
}
