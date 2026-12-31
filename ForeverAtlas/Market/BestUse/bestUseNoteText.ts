// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { ValueKinds } from '../../Localization/translateNote';

/** Sentences the server sends with the uses of a held item, keyed as in `BestUseNotes`. */
export const bestUseNoteText = defineTranslations('en', {
    'best-use.sell-not-tradeable': 'This item cannot be sold at auction.',
    'best-use.sell-no-price': 'No price has been observed for this item in this market.',
    'best-use.sell-no-listings': 'The market scan has no listings to value this item from.',
    'best-use.sell-ask-only': 'Only a current ask was observed; there is no supported reference price to value a sale.',
    'best-use.sell-basis': 'Auction reference ({0}) from {1}, observed {2}',
    'best-use.sell-basis-undated': 'Auction reference ({0}) from {1}',
    'best-use.vendor-no-price': 'No vendor sell price has been observed for this item.',
    'best-use.vendor-basis': 'Vendor sell price from {0}, observed {1}',
    'best-use.vendor-basis-undated': 'Vendor sell price from {0}',
    'best-use.recipe': '{0} → {1} × {2}',
    'best-use.craft-unused': 'The recipe does not use this item.',
    'best-use.craft-not-tradeable': 'The crafted item cannot be sold at auction.',
    'best-use.craft-no-output-price': 'No price has been observed for the crafted {0} in this market.',
    'best-use.craft-no-reagent-cost': 'No cost is known for the other reagent item #{0}.',
    'best-use.craft-too-large': 'The value is too large to represent.',
    'best-use.craft-basis': 'Craft {0}: {1} × {2} sells at {3} each (auction reference, {4}, observed {5}); uses {6} per craft',
    'best-use.craft-basis-undated': 'Craft {0}: {1} × {2} sells at {3} each (auction reference, {4}); uses {5} per craft',
    'best-use.craft-basis-less-others': 'Craft {0}: {1} × {2} sells at {3} each (auction reference, {4}, observed {5}), less {6} of other reagents at their cheapest known cost; uses {7} per craft',
    'best-use.craft-basis-less-others-undated': 'Craft {0}: {1} × {2} sells at {3} each (auction reference, {4}), less {5} of other reagents at their cheapest known cost; uses {6} per craft',
    'best-use.goal-none': 'No open goal asks for this item.',
    'best-use.goal-needed': 'Needed by {0} (needs {1}, held {2})',
    'best-use.goal-also': '{0} (needs {1}, held {2})',
    'best-use.goal-no-copper': 'A goal has no copper value; keeping the item serves it.',
}, {
    nb: {
        'best-use.sell-not-tradeable': 'Denne gjenstanden kan ikke selges på auksjonen.',
        'best-use.sell-no-price': 'Ingen pris er observert for denne gjenstanden i dette markedet.',
        'best-use.sell-no-listings': 'Markedsskanningen har ingen oppføringer å verdsette denne gjenstanden ut fra.',
        'best-use.sell-ask-only': 'Bare en prisantydning akkurat nå er observert; det finnes ingen sikker nok referansepris å verdsette et salg med.',
        'best-use.sell-basis': 'Auksjonsreferanse ({0}) fra {1}, observert {2}',
        'best-use.sell-basis-undated': 'Auksjonsreferanse ({0}) fra {1}',
        'best-use.vendor-no-price': 'Ingen salgspris hos forhandler er observert for denne gjenstanden.',
        'best-use.vendor-basis': 'Salgspris hos forhandler fra {0}, observert {1}',
        'best-use.vendor-basis-undated': 'Salgspris hos forhandler fra {0}',
        'best-use.recipe': '{0} → {1} × {2}',
        'best-use.craft-unused': 'Oppskriften bruker ikke denne gjenstanden.',
        'best-use.craft-not-tradeable': 'Gjenstanden som lages, kan ikke selges på auksjonen.',
        'best-use.craft-no-output-price': 'Ingen pris er observert for {0}, som lages, i dette markedet.',
        'best-use.craft-no-reagent-cost': 'Ingen kostnad er kjent for den andre reagensen, gjenstand #{0}.',
        'best-use.craft-too-large': 'Verdien er for stor til å vises.',
        'best-use.craft-basis': 'Lag {0}: {1} × {2} selges for {3} per stk. (auksjonsreferanse, {4}, observert {5}); bruker {6} per gang',
        'best-use.craft-basis-undated': 'Lag {0}: {1} × {2} selges for {3} per stk. (auksjonsreferanse, {4}); bruker {5} per gang',
        'best-use.craft-basis-less-others': 'Lag {0}: {1} × {2} selges for {3} per stk. (auksjonsreferanse, {4}, observert {5}), minus {6} for andre reagenser til laveste kjente kostnad; bruker {7} per gang',
        'best-use.craft-basis-less-others-undated': 'Lag {0}: {1} × {2} selges for {3} per stk. (auksjonsreferanse, {4}), minus {5} for andre reagenser til laveste kjente kostnad; bruker {6} per gang',
        'best-use.goal-none': 'Ingen åpne mål ber om denne gjenstanden.',
        'best-use.goal-needed': 'Trengs til {0} (trenger {1}, har {2})',
        'best-use.goal-also': '{0} (trenger {1}, har {2})',
        'best-use.goal-no-copper': 'Et mål har ingen pengeverdi; å beholde gjenstanden tjener målet.',
    },
});

/** How the page shows the raw values of each sentence, by position. Positions not listed are shown as sent. */
export const bestUseValueKinds: ValueKinds = {
    'best-use.sell-basis': ['priceBasis', undefined, 'time'],
    'best-use.sell-basis-undated': ['priceBasis'],
    'best-use.vendor-basis': [undefined, 'time'],
    'best-use.recipe': [undefined, undefined, 'item'],
    'best-use.craft-no-output-price': ['item'],
    'best-use.craft-basis': [undefined, undefined, 'item', 'copper', undefined, 'time'],
    'best-use.craft-basis-undated': [undefined, undefined, 'item', 'copper'],
    'best-use.craft-basis-less-others': [undefined, undefined, 'item', 'copper', undefined, 'time', 'copper'],
    'best-use.craft-basis-less-others-undated': [undefined, undefined, 'item', 'copper', undefined, 'copper'],
};
