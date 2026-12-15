using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions;

namespace ForeverAtlas.Characters.PlannedAlts;

public record PlannedAltId(Guid Value) : ConceptAs<Guid>(Value);
public record IntendedClass(string Value) : ConceptAs<string>(Value);
public record IntendedRace(string Value) : ConceptAs<string>(Value);
public record IntendedRealm(string Value) : ConceptAs<string>(Value);
public record AltNameIdea(string Value) : ConceptAs<string>(Value);
public record AltPlanNote(string Value) : ConceptAs<string>(Value);

public enum PlannedAltPurpose
{
    BankAlt = 1,
    Crafter = 2,
    Farmer = 3,
    SecondMain = 4,
    Other = 5
}

public record PlannedAltIntent(
    IntendedClass Class, IntendedRace Race, CharacterFaction Faction, IntendedRealm Realm,
    PlannedAltPurpose Purpose, ProfessionKey? FirstProfession, ProfessionKey? SecondProfession, AltNameIdea? NameIdea, AltPlanNote? Note);
