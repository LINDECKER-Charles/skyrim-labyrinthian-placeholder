using System.Text.RegularExpressions;

namespace MaskPlaceholders.Verification;

/// <summary>
/// The busts belong to the game: it alone takes a mask, gives it back and plays their animations. Our scripts read their
/// state, and only change what they say.
/// </summary>
internal static partial class ScriptRules
{
    public static IEnumerable<string> Verify(string name, string source)
    {
        var code = Comment().Replace(source, string.Empty);
        foreach (Match call in Forbidden().Matches(code))
        {
            yield return $"{name} : {call.Groups[1].Value} n'a rien à faire dans ce mod, les bustes sont au jeu";
        }

        foreach (Match assignment in ForeignProperty().Matches(code).Where(a => a.Groups[1].Value != Game.Vanilla.LackProperty))
        {
            yield return $"{name} : écrit {assignment.Groups[1].Value} dans un autre script";
        }
    }

    [GeneratedRegex(@";.*$|\{[^}]*\}", RegexOptions.Multiline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"\b(BlockActivation|Activate|AddItem|RemoveItem|RemoveAllItems|EquipItem|UnequipItem|PlayAnimation\w*|PlayGamebryoAnimation|Delete|Reset|SetStage)\s*\(", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"^[^=\r\n""]*\.(\w+)\s*=(?!=)", RegexOptions.Multiline)]
    private static partial Regex ForeignProperty();
}
