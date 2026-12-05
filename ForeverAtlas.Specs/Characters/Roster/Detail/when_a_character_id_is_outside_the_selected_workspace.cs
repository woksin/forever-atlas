using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Roster.Detail;

public class when_a_character_id_is_outside_the_selected_workspace : Specification
{
    IReadModels _models;
    WorkspaceId _selected;
    CharacterDetail _foreign;

    void Establish()
    {
        _selected = WorkspaceId.New();
        _foreign = new(CharacterId.New(), WorkspaceId.New(), "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", DateTimeOffset.UnixEpoch, false, [],
            CurrencyBalances: new(SectionCompleteness.Complete, DateTimeOffset.UnixEpoch, [new(1, "Token", 5)], "test"));
        _models = Substitute.For<IReadModels>();
        _models.GetInstanceById<CharacterDetail>(_foreign.Id.Value).Returns(Task.FromResult<CharacterDetail?>(_foreign));
    }

    [Fact]
    public async Task should_return_the_character_in_its_own_workspace() =>
        (await CharacterDetail.CharacterById(_foreign.WorkspaceId, _foreign.Id, _models)).ShouldEqual(_foreign);

    [Fact]
    public async Task should_return_currency_balances_in_the_characters_own_workspace() =>
        (await CharacterDetail.CurrencyBalancesOnCharacter(_foreign.WorkspaceId, _foreign.Id, _models)).ShouldEqual(_foreign.CurrencyBalances);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_return_character_detail(bool exists) =>
        (await CharacterDetail.CharacterById(_selected, exists ? _foreign.Id : CharacterId.New(), _models)).ShouldBeNull();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_return_currency_balances(bool exists) =>
        (await CharacterDetail.CurrencyBalancesOnCharacter(_selected, exists ? _foreign.Id : CharacterId.New(), _models)).ShouldBeNull();
}
