# ADR 0022: A reserve is one quantity and one earmark per item and workspace

**Status:** Accepted for M3.

## Context

Spec §11.4 asks for reservations and earmarks so plans do not spend stock that is set aside. The spec does not fix their granularity.

## Decision

`SetItemReserve` records `ItemReserveSet` on an event source derived from workspace and item (`ItemReserveId.For`). It holds a quantity and a free-text earmark; quantity zero with no earmark clears it. Setting the same values again appends nothing. Inventory shows the reserve, what is available after it and any shortfall. The production plan subtracts the reserve before using owned stock and lists what it left alone under assumptions, not as a blocker.

## Consequences

A reserve cannot yet name a character, a location or a goal, and two purposes for one item share one number. When goals exist (M4), an earmark should point at a goal instead of free text; that is a new event, not a change to this one.
