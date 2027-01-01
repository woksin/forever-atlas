// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Other words for a page (its path) or a view (`page:view`), in English and Norwegian. Both languages always work,
 * since many players mix them. Add a word only when the page really does that job.
 */
export const searchWords: Readonly<Record<string, readonly string[]>> = {
    '/groups': ['next raid', 'raid overview', 'neste raid', 'raidoversikt'],
    '/groups/splits': ['gdkp', 'payout', 'share gold', 'utbetaling', 'deling'],
    '/groups/loot-rules': ['plus one', 'soft reserve', 'softres', 'ms+1', 'lootregler'],
    '/groups/supply-drive': ['consumables', 'flasks', 'potions', 'forbruksvarer', 'flasker', 'eliksirer'],
    '/groups/pick-a-night': ['poll', 'vote', 'raid night', 'avstemning', 'raidkveld'],
    '/groups/tonights-dungeon': ['which dungeon', 'what to run', 'party plan', 'hvilken dungeon', 'velg fangehull'],
    '/groups/fair-draw': ['raffle', 'lottery', 'random order', 'loddtrekning', 'tilfeldig'],
    '/groups/keep-or-pass': ['give away loot', 'step aside', 'gi bort loot', 'gi avkall'],
    '/groups/loot-rehearsal': ['simulate loot', 'compare loot rules', 'simuler loot', 'sammenlign regler'],
    '/groups/raid-jobs': ['raid jobs', 'raid assignments', 'interrupts', 'raidoppgaver', 'oppgavefordeling', 'avbrudd'],
    '/groups/fair-bench': ['raid bench', 'sit out', 'raid rotation', 'raidbenk', 'stå over', 'benkrotasjon'],
    '/groups/settle-up': ['split expenses', 'shared costs', 'who owes what', 'del utgifter', 'oppgjør', 'hvem skylder hva'],
    '/agenda/events': ['run roster', 'sign up', 'signup', 'påmelding'],
    '/agenda/be-ready': ['when to log in', 'countdown', 'raid start', 'når logge inn', 'nedtelling'],
    '/agenda/one-more-run': ['run time', 'time left', 'stop time', 'rekker jeg', 'tid igjen', 'stopptid'],
    '/workshop/craft-for-a-player': ['crafting fee', 'customer materials', 'pris for å lage', 'kundens materialer'],
    '/farming/farm-or-buy': ['drop chance', 'farming calculator', 'break-even', 'droppsjanse', 'farmekalkulator', 'lønner det seg'],
    '/inventory:restock': ['refill', 'buy again', 'fyll på'],
    '/inventory:routing': ['send to alt', 'send til alt'],
    '/market:sell': ['what to sell', 'hva kan jeg selge'],
    '/market:appraise': ['price check', 'worth', 'prissjekk', 'verdi'],
    '/progression:gear': ['equipment', 'bis', 'utstyr'],
};
