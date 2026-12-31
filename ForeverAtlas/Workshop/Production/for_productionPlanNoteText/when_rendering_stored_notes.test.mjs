// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { productionPlanNoteText } from '../productionPlanNoteText.ts';

test('translates only recognised complete sentences in Norwegian, holding the stored text intact', () => {
    const stored = 'Only 3 are listed at this price; the price of the remaining 8 is unknown.';
    const unknown = `Verify in game. ${stored}`;
    const ambiguous = 'A uses B uses the Shared cooldown: only one can be made per cooldown, so the plan covers one.';
    assert.equal(productionPlanNoteText(stored, 'nb-NO'), 'Bare 3 er lagt ut til denne prisen. Prisen for de resterende 8 er ukjent.');
    assert.equal(productionPlanNoteText('Chosen from 2 characters with the recipe: cooldown readiness first, then reagents already held.', 'nb'),
        'Valgt blant 2 karakterer med oppskriften: først etter om nedkjølingen er klar, deretter etter materialer de allerede har.');
    assert.equal(productionPlanNoteText(unknown, 'nb'), unknown);
    assert.equal(productionPlanNoteText(ambiguous, 'nb'), ambiguous);
    assert.equal(productionPlanNoteText(stored, 'en'), stored);
});

test('translates a crafter reason with stale profession data, and keeps an unknown reason as stored', () => {
    const unknown = 'Some other reason. The profession data is stale.';
    assert.equal(productionPlanNoteText('Selected crafter. The profession data is stale.', 'nb'), 'Du valgte denne karakteren. Yrkesdataene er utdaterte.');
    assert.equal(productionPlanNoteText(unknown, 'nb'), unknown);
});

test('recognises a cooldown of a character whose name has a space', () => {
    assert.equal(productionPlanNoteText('The transmute cooldown of Demo Alembic is not ready until 2026-10-01 10:00:00Z.', 'nb'),
        'Nedkjølingen for transmute hos Demo Alembic er ikke klar før 2026-10-01 10:00:00Z.');
});

test('hands a provider quote with separators in its evidence to the quote translation', () => {
    const stored = 'Selected quote considered for Silk Cloth (#4306): minimum ask · blizzard · 2026-10-01T10:00:00.0000000+00:00 · eu-1 · v1 · Observed · high confidence.';
    assert.deepEqual(productionPlanNoteText(stored, 'nb', note => JSON.stringify([note.key, note.values])),
        JSON.stringify(['advice.workshop-quote-ask', ['Silk Cloth', '4306', 'blizzard', '', '2026-10-01T10:00:00.0000000+00:00', 'eu-1 · v1 · Observed · high confidence']]));
});
