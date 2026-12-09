namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class RealmClockFields
{
    internal static ExportedRealmClock? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (fields.OptionalInt32("version") != 1 || completeness != SectionCompleteness.Complete || observedAt is not { } at) return null;

        var reading = new ExportedRealmClock(at, fields.Text("realm"), fields.Int32("minuteOfDay"));
        return reading.IsValid() ? reading : throw fields.Invalid("realmClock", "must contain a plain realm name and a minute from 0 to 1439");
    }
}
