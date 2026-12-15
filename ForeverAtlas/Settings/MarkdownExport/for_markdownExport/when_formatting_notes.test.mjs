// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { formatMarkdownExport } from '../markdownExport.ts';

const options = { dateNotRecorded: '(missing date)', nextSteps: '(steps)' };
const character = { id: 'character:1', title: '../Lúna?' };
const goal = { id: 'goal:1', title: 'Lúna' };
const workspace = { id: 'workspace', title: 'Workspace notes' };
const privateNotes = [
    { id: 'journal:1', group: character, title: 'Journal', isPrivate: true, body: 'My secret journal text.' },
    { id: 'encounter:1', group: workspace, title: 'Encounter prep', isPrivate: true, body: 'My secret prep text.' },
];

for (const selected of [[], [privateNotes[0].id], [privateNotes[1].id]]) {
    test(`only explicitly chosen private notes leave the formatter (${selected.join(', ') || 'none'})`, () => {
        const files = formatMarkdownExport(privateNotes, { ...options, includedPrivateIds: new Set(selected) });
        assert.deepEqual(files.map(file => privateNotes.find(note => file.content.includes(note.body))?.id), selected);
    });
}

const entries = [
    { id: 'wanted:1', group: character, title: 'Wanted [item]', body: 'Look for ```` in the description.' },
    { id: 'journal:2', group: character, title: 'Journal', date: '2026-12-08', details: ['Tags: raid, mail'], body: 'Restock before raid.' },
    { id: 'goal:1', group: goal, title: 'Goal', details: ['Oldest evidence: 2 days'], steps: ['Restock ingredients'] },
    { id: 'place:1', group: workspace, title: 'Place', body: 'Meet here.' },
];
const format = notes => formatMarkdownExport(notes, { ...options, includedPrivateIds: new Set() });

test('groups by owner, not name, with safe distinct filenames', () => {
    const files = format(entries);
    assert.deepEqual(files.map(file => ({ name: file.fileName, sections: [...file.content.matchAll(/^## (.+)$/gm)].map(match => match[1]) })), [
        { name: 'atlas-lúna.md', sections: ['Journal', 'Wanted \\[item\\]'] },
        { name: 'atlas-lúna--2.md', sections: ['Goal'] },
        { name: 'atlas-workspace-notes.md', sections: ['Place'] },
    ]);
});

test('retains note text, tags, dates, evidence and next steps irrespective of query order', () => {
    const files = format(entries);
    assert.deepEqual(files, format(entries.toReversed()));
    assert.match(files[0].content, /2026-12-08[\s\S]*Tags: raid, mail[\s\S]*\(missing date\)[\s\S]*`````\nLook for ```` in the description\.\n`````/);
    assert.match(files[1].content, /Oldest evidence: 2 days[\s\S]*Restock ingredients/);
});
