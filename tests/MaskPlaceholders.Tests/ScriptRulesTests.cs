using MaskPlaceholders.Papyrus;
using MaskPlaceholders.Verification;

namespace MaskPlaceholders.Tests;

/// <summary>What makes sure that a click on a bust always does what the game wants.</summary>
public class ScriptRulesTests
{
    [Fact]
    public void Our_scripts_leave_the_busts_to_the_game() =>
        Assert.All(ScriptCompiler.Sources(Workspace.Locate()), s => Assert.Empty(ScriptRules.Verify(Path.GetFileName(s), File.ReadAllText(s))));

    [Theory]
    [InlineData("Bust.BlockActivation()", "BlockActivation")]
    [InlineData("akBust.Activate(Game.GetPlayer())", "Activate")]
    [InlineData("Game.GetPlayer().RemoveItem(Mask, 1)", "RemoveItem")]
    [InlineData("Bust.PlayAnimationAndWait(\"on\", \"TransOn\")", "PlayAnimationAndWait")]
    [InlineData("Master.Mask01placed = False", "Mask01placed")]
    [InlineData("Busts[Index].placed = True", "placed")]
    public void Taking_the_place_of_the_game_is_reported(string line, string named) =>
        Assert.Contains(named, Assert.Single(ScriptRules.Verify("A.psc", $"Function F()\n\t{line}\nEndFunction\n")), StringComparison.Ordinal);

    [Theory]
    [InlineData("Bust.defaultLackTheItemMSG = Words(Index)")]
    [InlineData("If Bust.myIndex == Index && Bust.placed != True")]
    [InlineData("; Bust.placed = True and Bust.Activate(None)")]
    [InlineData("Speakers[Index] = None")]
    public void Reading_a_bust_and_changing_what_it_says_is_allowed(string line) => Assert.Empty(ScriptRules.Verify("A.psc", $"\t{line}\n"));
}
