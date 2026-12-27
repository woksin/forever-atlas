# Raid night bingo

- `bingoCard.ts` and `ownSquares.ts` hold the rules. The same word, name and list give the same card. A square's id decides its place, so renaming an id changes cards. The shuffle is shared with the fair draw in `../repeatableShuffle.ts`.
- `BingoGame` owns the stored state (`bingoStorage.ts`) and passes it down. `OwnSquaresSection` keeps only an unsaved draft.
- Nothing is sent to the server.
