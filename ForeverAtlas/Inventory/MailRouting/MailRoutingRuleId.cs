namespace ForeverAtlas.Inventory.MailRouting;

public record MailRoutingRuleId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<MailRoutingRuleId>
{
    public static readonly MailRoutingRuleId NotSet = new(Guid.Empty);

    public static MailRoutingRuleId New() => new(Guid.NewGuid());

    public static implicit operator MailRoutingRuleId(Guid value) => new(value);
}
