# Supply drive screen

`SupplyDrivesScreen` owns the one page query and hands `refresh` down. The page is reread after a successful command, when private pages change and when imported characters change.

Each form owns its input, its busy and error state (`useSupplyCommand`) and the id it sends (`useSubmissionId`). The id stays the same when a reply may have been lost, so sending again records nothing twice. It is renewed after success, and when the form is changed after a validation refusal.

`supplySentence` and `openListText` are pure and tested with `node --test`. The copied list holds no own stock, and no names unless the player ticks the choice.
