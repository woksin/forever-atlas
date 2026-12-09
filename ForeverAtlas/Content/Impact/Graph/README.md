# Content impact view

`ContentImpactView` reads `ImpactForFact` for the selected fact. It passes only authorization, pending, and success to `resolveQueryStatus` so refusal wins, settled failures remain separate from empty results, and a pending refresh with cached data keeps the graph visible. The generated singleton's initial `{}` is not a graph; only a result with a fact ID can supply graph rows. The view does not own the command forms or query data.

Use a native table for the traversed relations. Components 4.82.0 `DataTableCore` renders all body cells as `td` and its cell part cannot render a row header. The source subject is a `th scope="row"`; From, Relation, and To are `th scope="col"`. Keep the localized table name, keyboard-scrollable container, and pinned first column on narrow screens. The other native headings, lists, and divider supply document structure rather than interactive controls.
