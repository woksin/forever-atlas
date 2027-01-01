# Craft for a player

Enter each material you supply as `4 x 12s Mageweave Cloth`: whole quantity (1–10,000), price per item as one coin amount without spaces (`1g20s`), then the name. A name cannot start with another coin amount. Blank lines are ignored. An unreadable line, including a zero quantity, blocks the whole answer and is reported by line number.

Amounts accept a decimal comma or point and must be non-negative, whole copper. Other coin fields also accept spaces (`1g 20s`). Time accepts 0–600 minutes, with up to nine decimal places. Empty or zero time is not counted. Positive time requires an hourly value; explicitly entering `0g` means your time is free. The optional name is limited to 80 characters, trimmed and used only in the message.

The cost of your time is rounded up to whole copper, so the parts add up to the asking price. With no cost or positive offer, show a neutral prompt. An offer equal to materials leaves nothing for you but is not a loss; an offer equal to the asking price is not below it. The offer per hour is rounded to the nearest copper. Coin inputs and the asking price are limited to JavaScript's maximum safe whole copper; larger hourly results are not displayed as a number.

The draft stays in this page. There are no price lookups, mail costs, requests or saves.
