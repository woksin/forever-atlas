# Who does what

- `raidJobInput.ts` reads one job per line. A blank list means nobody can do the job. Any input error withholds the plan.
- `raidJobs.ts` fills every possible place, then transfers jobs along paths until no transfer can improve the spread. Choices follow input order.
- Job and player names are limited to 40 Unicode code points and 100 UTF-8 bytes. This leaves room for any whole job name and player name on the same 255-byte chat line.
- Nothing is stored or sent. Atlas only uses what the reader types.
