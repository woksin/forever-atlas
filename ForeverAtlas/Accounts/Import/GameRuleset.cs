namespace ForeverAtlas.Accounts.Import;

public record GameRuleset(string Value) : ConceptAs<string>(Value)
{
    public static readonly GameRuleset Unknown = new("Unknown");

    public static readonly string[] Known = ["PvE", "PvP", "RP", "RP-PvP", "Hardcore"];

    internal const string ChoiceError = "Choose the ruleset: Normal (PvE), PvP, Roleplay, Roleplay PvP or Hardcore.";

    public static implicit operator GameRuleset(string value) => new(value);
}
