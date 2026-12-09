# Item paste resolver

`ItemPasteInput` is controlled by its form. Changing the text clears the item selection; a current `ResolvePastedItem` result or an explicit picker selection can set it. Render the selection as a preview and use only its item ID when running a save command. An extracted but unobserved ID stays in the helper text and is never a selection. Existing saved values can be displayed by passing their selection directly.

The query reads only `ItemInfo` in the selected workspace. Callers with an existing picker can provide observed choices independently of paste lookup. See [ADR 0309](../../../../docs/decisions/0309-item-paste-resolver.md).
