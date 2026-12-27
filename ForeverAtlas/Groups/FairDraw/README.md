# Fair draw

- `fairDraw.ts` holds the rules. The same names and word give the same order. The shuffle is shared with bingo in `../repeatableShuffle.ts`; changing it changes both.
- The names are locked before the word is typed. Otherwise one person could try words until they like the result.
- Nothing is stored or sent, and no award is recorded.
