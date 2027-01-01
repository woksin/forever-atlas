# Group loot: splits, loot rules and the council

These tools help a group agree on how loot works before it drops, and remember what was decided. **Atlas does not award anything.** It shows what people agreed and what members chose to share. People decide.

Choose **Groups** in the left navigation. It opens **Next raid**, a short overview of the raid night, supplies, loot profiles and splits, each with a link to its page. The links at the top of the page lead to **Raid prep**, **Loot rules**, **Loot council**, **Group splits**, **Supply drive**, **Pick a night**, **Group members**, **Fair draw**, **Keep or pass**, **Rehearse loot rules**, **Tonight's dungeon**, **Who does what**, **Fair bench**, **Settle up** and **Bingo**. The loot pages need a real workspace. The demo workspace only has a read-only sample split.

![Next raid: one line each for raid night, supplies, loot profiles and splits, with invented data](../screenshots/next-raid.png)

To see loot rules and the council in Norwegian Bokmål, choose **Norsk bokmål** under **Settings → Display → Language**. The pages are called **Bytteregler** and **Bytteråd**.

> Developer preview. None of this has been verified in a live Forever client.

## Start with group members (`/groups/members`)

A group member is a label you type for someone you play with, such as "Tank Dave". Splits, loot rules and the council all use these labels.

- Labels stay on this device, in this workspace. They are not in backups, exports or assistant tools, so you retype them if you move to another machine.
- A label is removed 90 days after you last use it, unless an open split or the council still refers to it. You can also forget one at any time. Older records then show "Forgotten member".
- If you have turned on Players met, you can pick a name from it. Nothing is copied until you pick.

## Agree the rules first (`/groups/loot-rules`)

Agree a version of your rules, note who agreed, and use **Copy rules** to send the terms to the group. The text starts in the app's language. If your group speaks another one, pick English or Norsk bokmål under **Language of the text** before you copy.

Pick one template:

| Template | What you agree on |
| --- | --- |
| Loot council | Which criteria the council looks at, and in what order: raid impact, BiS rank / horizon, upgrade size, attendance, recent wins |
| MS+1 | Main-spec before off-spec, with a win counter that resets weekly (Monday 00:00 UTC) or each raid |
| Soft reserve | Reserves per person, rolls for ties, and what happens to unreserved drops |
| Priority list | For chosen items, an order of seats or roles |

A new version replaces the old one from the time it is agreed. Each award in the decision log uses the version in force on the award date. You can record, revise and void awards, and write a private reason. Do not put names in the reason. Reasons and raid labels stay on this device and are not in backups or exports.

To bring in past awards, use **Import award history** with your own Gargul or RCLootCouncil SavedVariables file. Only awards whose winner matches one of your group members by Name-Realm are added, and you confirm after a preview.

Imported awards arrive with no loot rule. To set it, tick **Show only imported awards with no loot rule** in the decision log, select the awards, and choose the rule that was used. **Check selected awards** shows which awards the rule fits, and why it does not fit the others. Atlas never guesses the rule. Imported awards have a date but no time, so Atlas uses the rules in force at the start of that day (UTC). Rules you agree during a day count for imported awards from the next day. Awards from before that stay without a rule. Importing the same file again keeps the rule, and so do backups.

If you set the wrong rule, use **Change loot rule** on that award in the decision log. The new rule must also have been part of the rules in force at the start of the award date (UTC).

### Copy who got what

After the raid, open **Copy the awards from one raid** above the decision log. Choose the raid and the language, read the preview, and press **Copy awards**. The text lists each item with its winner and the loot rule, oldest first. Paste it wherever your group talks; Atlas sends nothing.

- Untick **Include the names of the winners** to list only items and rules.
- The raid label is private, so it is left out unless you tick **Include the private raid label**.
- Private reasons and candidates are never in the text, and voided awards are left out.
- An item Atlas has no name for is shown with its ID.

### Note who stepped aside

Sometimes a member wants an item, has a good claim to it, and still lets someone else have it. By the next raid that is easily forgotten. Under an award in the decision log, open **Note who stepped aside**, choose the member and press **Add note**. You can add several members, and remove a note again.

- The note is on the award, in **Recorded wins** and on the council board. It never changes the sort order. What it is worth is up to your group.
- You cannot note the winner. If you void the award, its notes disappear. If you change the winner to someone who had stepped aside, that person's note is removed.
- Adding a note does not extend how long a member's label is kept.
- Notes are in backups, with members as opaque ids and not names, like the rest of the log. They are not part of **Copy awards**.

![Recorded wins and an award where Brannoc stepped aside for Sella, with invented members](../screenshots/stepped-aside.png)

### Recorded wins

The **Recorded wins** table has a row for every current member: last recorded win, wins in the last 4 and 12 weeks, and which clauses those 12-week wins used. It also counts how often the member stepped aside in the last 12 weeks. Under MS+1 it also shows the counter. Members with no recorded win come first, then those whose last win is longest ago. That is a sort order, not advice about who should get the next item.

The text above the table says which dates the log covers and how many awards have no loot rule. "None recorded" only means the log has no win for that member. Voided and future-dated awards do not count, and winners you have forgotten are added together in one row.

## Let members share their own profile

A member who has their own Atlas can choose **Share loot profile** on the Progression page for their character. They tick what to include (identity, equipped items, gear targets, upgrade differences, a typed sim difference, recent wins, attendance, a validity date), preview the complete file, and send it to you themselves. Nothing is uploaded.

Treat every value as self-reported. The council cannot verify it.

## Check who still needs to send a profile (`/groups/council`)

The top of the page shows how many members have a ready profile. Open the line to see who is missing one, whose has expired, and whose expires within 7 days. A profile that expires soon still counts as ready.

**Copy request** copies a short message you can paste in your group chat. Atlas does not send it. The message has no names unless you tick the box, and the box is cleared when you reload the page.

## See who wants what before the raid (`/groups/council`)

Open **Who wants what tonight** and choose **Show wanted items**. Items that two or more members want come first; items wanted by one member are in a closed list below. Each line gives the member's own BiS rank, longevity and upgrade size, and says when one of them is unknown.

Choose an item to open it on the board below. It is added to your drop list once; choosing it again opens the same drop.

- Only profiles that can be read and have not expired count.
- Items a member already wears are left out, unless their profile asks for another copy.
- A recorded win is noted, but the item stays on the list.
- Upgrade sizes are not compared. Each one uses the member's own scale, so a bigger number for one member does not mean a bigger upgrade than a smaller number for another.
- Atlas does not know which boss drops an item.

## Look at one item together (`/groups/council`)

1. Import each shared file and choose which member it belongs to.
2. Enter an item ID, or paste an in-game or Wowhead item link.
3. Read the table: BiS rank, horizon, upgrade size, what is equipped, higher-ranked items for that slot, recent wins (4 weeks) and attendance weeks.

**Not on list** means the member shared a target list and the item is not on it. **Rank unknown** means the item has no rank on the list, or the member did not share one.

A profile past its "valid until" date is shown as expired and is not ranked. A file without a date is treated as valid for 14 days and marked "assumed". **Forget profile** removes it from your device. An imported profile is also removed once it is more than 30 days past its "valid until" date.

### Work through several drops

Paste several items at once in the same box, separated by commas, spaces or new lines. In-game links can also follow each other directly. With two or more drops, Atlas lists them in the order you pasted them, each marked open, decided or skipped.

- Choose a drop to open it. **Next drop** goes to the next open one, and **Skip** leaves the current one for later. Choose a skipped drop to reopen it.
- Recording a decision marks only the drop you have open. Cancelling does not. Two copies of the same item are two drops, and the second starts with empty council inputs.
- Items you add later go to the end of the list. The list holds up to 40 drops.
- Atlas does not look up item names here. Text it cannot read stays in the box so you can replace it with a link or ID.

The list is not saved. It disappears when you reload or leave the page, or press **Clear list**. Recorded decisions stay in the log.

### How the order works

The app calculates no overall score. It sorts candidates by your agreed criteria, one at a time: the first criterion orders everyone, the next one only separates people who are still tied.

- If someone in a tied group is missing a value the current criterion needs, that group stays tied and the screen names what is missing. Unknown is not treated as low. The exception is upgrade size: a candidate without a number sorts after those who have one.
- Fewer recent wins sorts first. More observed raid weeks sorts first.
- **Upgrade size** is each member's own weighted stat sum, using their own stat weights. It is not a simulation, and two members' numbers may not be on the same scale.
- Without agreed rules there is no sort order.
- Under a candidate's recent wins you also see which items they stepped aside for in the last 12 weeks, and how many days ago, if you have noted it. This does not affect the order.

### Who leads on each criterion

With loot council rules and at least two criteria, a short list under the table takes each agreed criterion on its own and names who comes first. It shows when the criteria point to different people, which is usually what the argument is about. It counts only candidates ticked **Include in decision**, says who a value is not known for, and recommends nobody.

## Worked example

The characters are invented. Your group agreed on **BiS rank / horizon**, then **upgrade size**, then **recent wins**. A two-handed axe drops.

| Member | Their rank for the axe | Horizon | Upgrade size (own weights) | Wins, 4 weeks |
| --- | --- | --- | --- | --- |
| Brannoc | #1, best in slot | Final | +12 | 1 |
| Sella | #3 | Until next tier | +31 | 0 |

Atlas lists **Brannoc first**, because BiS rank comes first in your order and the later criteria never come into play. It does not hide Sella's case: her larger upgrade is in the next column.

The list under the table puts both cases side by side: Brannoc leads on BiS rank / horizon, while Sella leads on upgrade size and recent wins.

Had the group agreed to put upgrade size first, Sella would be listed first. Neither order is "correct". That is why you agree on it before the drop.

Things worth saying out loud before you decide:

- Brannoc keeps the axe for good ("Final"). Sella expects to replace it.
- Sella gains more today, but +31 and +12 come from different weights.
- "Replaced soon by" lists higher-ranked items a member has for that slot. It does not predict what will drop.

Now add a third member, Odo, whose profile does not list the axe. His rank is unknown, so all three show as tied with the BiS rank named as missing. Ask Odo to update his file, or uncheck him from the decision and talk it through.

The council picks a winner and can press **Record decision** to log the candidates, winner, clause applied and reason. The log is what makes the next night fair: everyone can see which rule was used.

## Split the gold (`/groups/splits`)

For gold runs, add seats and minutes present, the pot items and the costs. Choose **Equal** or **Time present** weighting and a banker cut of 0–20%. Confirm each sale yourself: a matching item ID does not prove the sale belongs to the group. Then copy the statement and tick off payouts. Any rounding remainder goes to the first seat.

**Start from a run.** Choose one of your finished runs under **Start from a run** (the 10 latest are listed). Atlas fills in the instance and the date; check them and the seats, then tick the items that were group loot. Nothing is ticked for you, and estimates start empty. A run already used this way offers **Open split** instead.

- A run recap lists only what your own character received, not what others in the group got.
- A run means you left the instance, not that it was cleared. Leaving and entering again makes two runs.
- Looted gold is not added, because a split counts confirmed sales.
- Items with a quantity above 10,000 cannot be added. To set an estimate, remove the item and add it again.
- Only splits started from this list are recognised as already split. A split typed by hand is not, and neither is a split restored from a backup, because restoring gives it a new identity.

## Collect supplies (`/groups/supply-drive`)

Start a supply drive with a name and a date, then add a line for each item with the amount you need. Pick an item Atlas has seen, or type its item ID. Do not use people's names in the drive name; it is saved in your history and backups.

For each line, choose a group member and an amount, then **Promise** or **Hand in**. A hand-in first counts against that member's own promise, so the same items are not counted twice. **Still need** leaves out what is already promised or handed in.

- Under each line you can withdraw a promise, remove a hand-in or change the amount. A line can be removed when it has no promises or hand-ins.
- **Your characters hold** counts bags and bank only, with the age of the oldest reading used. "At least" means some bags or banks have not been read completely. Unknown is not zero. Bound items are counted even though you cannot hand them over.
- **Copy open list** copies the drive name, date and what is still missing. It has no names unless you tick the box, and that choice is not remembered. Nothing is sent.
- **Close drive** cannot be undone. Start a new drive if you closed one by mistake.
- A forgotten member shows as **Forgotten member**, and the totals stay the same. A page that was already open shows the old name until it is loaded again.
- A workspace holds up to 50 supply drives, and closed ones count. A drive holds up to 40 lines and 500 promises and hand-ins together, and removed ones count.

![Supply drive with sample items, one line covered and one still open](../screenshots/supply-drive.png)

## Pick a night (`/groups/pick-a-night`)

Choose two to seven dates and select **Create poll**. In the grid, note what each group member answered: **Yes**, **Maybe**, **No** or **No answer**. Choosing **No answer** takes an answer back.

- The headline names the night that works for the most people: the most yes, then the most maybe. Tied nights are all named. A member who has not answered is not counted as no.
- **Question for the group** gives you the dates as a question to copy to a chat. It has no names. Nothing is sent.
- **Choose** marks a night. You can choose another one later. **Plan this run** then opens the run roster on **Agenda → Events** with the date filled in, and **Start a supply drive** opens the supply drive form with the same date. Nothing is saved until you send the form.
- Open the run in the run roster to see **What the run still needs**. Write how many tanks, healers and damage dealers you want, and copy the text that asks for the rest. It never holds names.
- **Remove poll** removes the poll and its answers from the page. Like other history, the earlier records stay until the workspace is erased.
- A workspace holds up to 50 polls. Remove an old one to make room.

![Raid night poll with three dates and the answers of three invented members](../screenshots/pick-a-night.png)

## Trade windows

Where a matching item was seen in your bags, the split pot and the loot rules pages can show roughly how long it is still tradable to the group. It is an estimate from your last bag read, about a matching bag item and not necessarily the awarded one. No read means "unknown". Check in game.

## Settle a tie with a fair draw (`/groups/fair-draw`)

Use it when two people are equal for an item, or when nobody wants to tank.

1. Write one name per line, or choose **Add all group members**. Choose **Lock the names**.
2. Read the **names code** aloud. Anyone who locks the same names in their own Atlas sees the same code.
3. Ask someone who is not in the draw to say a word. Type it and choose **Draw**.

You get all the names in order. The same names and the same word always give the same order, so anyone can check it. Capitals, spacing and the order you wrote the names in do not matter.

Lock the names before the word is said. Someone who knows the word first could add or change a name until they like the result.

![Fair draw: an order of invented names with a code everyone can compare](../screenshots/fair-draw.png)

**Copy the result** gives the word, the names code and the order as text. Atlas saves and sends nothing, and does not record an award. If the draw settled who gets an item, record it under **Loot rules** yourself.

## Decide whether to keep or pass (`/groups/keep-or-pass`)

You won an item that is number one on your list, and someone else could use it more right now. This page helps you answer. It works in the demo workspace too.

1. Type the item, what you use now and its place on your list. **Keep or pass?** beside a target on the gear target board fills in what Atlas knows.
2. Type your own guess at the drop chance, how many runs you do in a week, and how many others will want the item next time. Atlas does not know the real drop chance.
3. Read how many of 100 players in your place would have won another one after 4, 8 and 12 weeks.
4. Copy the message for keeping or the one for passing, and paste it in your chat.

The numbers assume the same drop chance every run, and that everyone who wants the item has the same chance at it. The page does not say what you should do. Atlas saves and sends nothing. If you pass and your group keeps its log in Atlas, [note who stepped aside](#note-who-stepped-aside) so it is remembered.

![Keep or pass: the chance of winning another one after 4, 8 and 12 weeks, and a message for either answer](../screenshots/keep-or-pass.png)

## Rehearse loot rules (`/groups/loot-rehearsal`)

Not sure which rule to agree on? This page shows how the rules could play out before anyone's loot is at stake. Atlas makes up 100 seasons and plays each of them once under every rule, with the same drops and the same wishes. It works in the demo workspace too.

1. Type how many you are, how many weeks to play, how many items drop per raid, how many different items can drop, and how many of them each raider wants.
2. Compare the rules on four questions: how many got the item they wanted most, how long the unluckiest raider went without an item, how many ended with nothing, and how far apart the fewest and the most items for one raider were.
3. Choose **Make up other seasons** and see if a difference is still there. If it disappears, it was luck.

With the numbers the page starts with, soft reserve gives more raiders their top item, and giving to the one who has waited longest makes the longest wait shorter. No rule is best at everything, and the page does not pick one.

| Rule | How it is played here |
| --- | --- |
| Open roll | Everyone who wants the item rolls |
| MS+1 | Those with the fewest items this week roll; the count starts over every week |
| Soft reserve | Everyone reserves the item highest on their list that they do not have; if nobody reserved a drop, everyone who wants it rolls |
| Priority list | A fixed order of raiders for each item, made up at random |
| Longest wait first | The one who has gone longest without an item gets it |

Atlas cannot rehearse a loot council, because a council weighs each case. **Longest wait first** is one way a council could decide.

The seasons are simpler than a real raid: everyone attends, every item is equally likely to drop, wishes are random, and how much an item helps is not counted. Nothing is saved or sent, and no members or items from your workspace are used.

![Rehearse loot rules: bars that compare five rules over 100 made-up seasons](../screenshots/loot-rehearsal.png)

## Plan tonight's dungeon (`/groups/tonights-dungeon`)

Everyone wants to go somewhere else, and there is time for two runs. This page finds the runs that help most of you. It works in the demo workspace too.

1. Write one player per line: a name, a colon, then the dungeons, with commas between them. You can add why in parentheses, such as `Torvald: Deadmines (axe)`. **Try an example** fills in five invented players.
2. Type how many hours you have.
3. Correct the time for each run. It starts at 60 minutes, or at the median of the runs Atlas has seen in this workspace. That median is time inside the dungeon, so add the way there.
4. Read the plan, and copy the message for the group.

The plan helps as many players as it can. Between plans that help equally many, it takes the one that grants most wishes, and then the shortest evening. The run that helps most players goes first, in case someone has to leave. If somebody gets nothing, the page says who, and how much more time would give everyone something.

There is room for 40 players and 12 dungeons. Atlas does not check levels, roles or quests, and it does not know how long a dungeon takes for your group. It saves and sends nothing, and the text is gone when you leave the page.

![Tonight's dungeon: a plan with two runs for five invented players, and who gets something in each](../screenshots/tonights-dungeon.png)

## Who does what (`/groups/raid-jobs`)

Write one job per line, like `Interrupts, 3: Mira, Bram, Oda`. Leave out the number if you need one player. **Try an example** fills in a made-up raid.

Atlas fills as many places as it can and spreads the jobs out. See the plan by job or by player, check what still needs a player, and copy a message for your group. Atlas only knows what you type. It does not check class, role or range, and it saves and sends nothing.

![Who does what: five raid jobs shared among six invented players, by job and by player](../screenshots/raid-jobs.png)

## Share the bench fairly (`/groups/fair-bench`)

Use this page when more players sign up than there are places. It works in the demo workspace too.

1. Type the number of places, and how many tanks and healers you need.
2. Write one player per line: a name, a colon, the roles they can play, and how often they have sat out, like `Mira: tank/healer, 2`. Skip the role for damage, and the number if they have never sat out.
3. Read who sits out, and copy the message for the group.
4. Copy the **List for next time** and keep it. Tonight's turn is already added, so you can paste it in before the next raid.

Those who have sat out least sit out first. A tank or healer the raid needs plays instead, and the page says so. If two players are equal, Atlas draws between them. The same list always gives the same answer, whatever order the lines are in.

There is room for 80 players and 40 places. Atlas only knows what you type, and it saves and sends nothing.

![Fair bench: two of eight invented players sit out, with a message and a list for next time](../screenshots/fair-bench.png)

## Settle up (`/groups/settle-up`)

Use this page when several players have paid for things the group shares, such as flasks, food or repairs. It works in the demo workspace too.

1. Type the players, with commas or new lines between the names. Include those who paid nothing.
2. Write one payment per line: who paid, a colon, the amount, and what it was for, like `Mira: 12g 50s flasks`. Everyone shares it.
3. If only some of you share a cost, name them in parentheses at the end: `Oda: 3g oil (Oda, Bram)`. The one who paid only takes a share if you name them there.
4. Read who sends what, and copy the message for the group. The table shows what each player paid, their share and the difference.

Atlas finds a short list of payments, but not always the shortest possible. Every copper is counted. When an amount cannot be split evenly, the page says who pays the extra copper.

There is room for 40 players and 100 payments. Atlas does not check that anyone has paid, and postage is not included. It saves and sends nothing, and the text is gone when you leave the page.

![Settle up: four payments that settle what five invented players spent](../screenshots/settle-up.png)

## Raid night bingo (`/groups/bingo`)

A game for the evening, with no loot in it. Type **Tonight's word** and **Your name**, then choose **Make my card**. You get 24 squares about harmless things that happen in a group, and a free one in the middle. Tap a square when it happens. A full row, column or diagonal is a bingo.

![Raid night bingo card with two completed lines, made for an invented player](../screenshots/bingo.png)

- The same word, name and list give the same card, also after a language change. Capitals and spaces at the ends do not matter. Friends who type the same word get their own cards from the same list, because their names differ.
- Compare the **list code** under the inputs. The same code means the same list.
- **Your own squares** takes one square per line, up to 60 of them with 60 characters each. They are added to the built-in ones, or replace them if you choose **Use only my own squares** (you then need at least 24). Longer lines are left out, and the page says so. **Copy my square list** gives friends your lines.
- Changing the word, name or list starts the card with no ticks.
- **Copy card as text** gives a text for a friend without Atlas.

Word, name, ticks and your own squares stay in this browser, separately for each workspace. Atlas sends nothing, so nobody else sees your ticks. It also works without a workspace.

