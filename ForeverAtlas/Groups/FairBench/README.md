# Fair bench

- `fairBenchInput.ts` reads the places, optional role needs and one player per line. Any input issue withholds the plan. Names are limited to 40 Unicode code points and 100 UTF-8 bytes.
- `fairBench.ts` benches players with the fewest turns out first. A repeatable draw settles ties. A removal must leave enough players to match the same number of tank and healer places, counting each player once.
- The page copies whole names on chat lines of at most 255 UTF-8 bytes. The list for next time uses the same input format and adds tonight's turn out, up to 999.
- Atlas does not store or send the list. The group keeps its own copy for the next raid.
