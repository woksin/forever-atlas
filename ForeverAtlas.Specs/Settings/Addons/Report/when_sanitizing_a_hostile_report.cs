using ForeverAtlas.Settings.Addons.Report;

namespace ForeverAtlas.Specs.Settings.Addons.Report;

public class when_sanitizing_a_hostile_report : Specification
{
    static readonly DateTimeOffset Written = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    AddonInventoryReport _cleaned = null!;

    void Because() => _cleaned = AddonReportSanitizer.Clean(new(1, Written, false, 1,
    [
        new("Good", "|cffff0000Good|r Addon", "1.0", "C:\\Users\\someone\\author", "read", [16001, 0, -5], ["GoodDB", "../escape"], ["GoodChar"],
            [new("GoodDB", "account", "WTF/Account/REALNAME", Written, 10, 1), new("../escape", "account", "Account 1", Written, 10, 1),
             new("GoodDB", "other", "Account 1", Written, 10, 1)]),
        new("../outside", "Escape", null, null, "read", [], [], [], []),
        new("Good", "Duplicate", null, null, "read", [], [], [], [])
    ]));

    [Fact] public void should_drop_folders_that_are_not_plain_names() => _cleaned.Addons.Select(addon => addon.Folder).ToArray().ShouldEqual(["Good"]);
    [Fact] public void should_strip_game_markup_from_the_title() => _cleaned.Addons.Single().Title.ShouldEqual("Good Addon");
    [Fact] public void should_drop_an_author_that_looks_like_a_path() => _cleaned.Addons.Single().Author.ShouldBeNull();
    [Fact] public void should_keep_only_positive_interface_numbers() => _cleaned.Addons.Single().Interfaces.ToArray().ShouldEqual([16001]);
    [Fact] public void should_keep_only_identifier_shaped_variable_names() => _cleaned.Addons.Single().SavedVariables.ToArray().ShouldEqual(["GoodDB"]);
    [Fact] public void should_replace_a_real_account_name_and_drop_unknown_scopes() =>
        _cleaned.Addons.Single().Files.Select(file => file.Account).ToArray().ShouldEqual([AddonReportSanitizer.UnknownAccount]);
}
