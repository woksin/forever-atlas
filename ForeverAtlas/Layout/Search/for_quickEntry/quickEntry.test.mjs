import assert from 'node:assert/strict';
import test from 'node:test';
import { parseCopper, parseQuickEntry } from '../quickEntry.ts';

const english = { remind: 'remind', goal: 'goal', farm: 'farm', by: 'by', today: 'today', tomorrow: 'tomorrow',
    weekdays: 'sun|sunday,mon|monday,tue|tuesday,wed|wednesday,thu|thursday,fri|friday,sat|saturday' };
const bokmal = { remind: 'påminn', goal: 'mål', farm: 'farm', by: 'innen', today: 'idag', tomorrow: 'imorgen',
    weekdays: 'søn|søndag,man|mandag,tir|tirsdag,ons|onsdag,tor|torsdag,fre|fredag,lør|lørdag' };
const keywords = [english, bokmal];
// Wednesday 14 January 2026, 10:00 local time.
const now = new Date(2026, 0, 14, 10, 0);
const parse = input => parseQuickEntry(input, now, keywords);

for (const [text, copper] of [['1g20s', 12000], ['1.5k', 15000000], ['250g', 2500000], ['1g20s5c', 12005], ['0.00005g', undefined], ['12', undefined]]) {
    test(`${text} reads as ${copper ?? 'no amount'} copper`, () => assert.equal(parseCopper(text), copper));
}

for (const [prefix, direction] of [['+', 'income'], ['-', 'expense']]) {
    test(`${prefix} starts ${direction} and keeps the description`, () => {
        assert.deepEqual(parse(`${prefix}250g repairs`), { kind: 'ledgerEntry', direction, copper: 2500000, description: 'repairs' });
    });
}

test('an unknown verb or plain words stay normal search', () => {
    assert.equal(parse('buy 250g sword'), undefined);
    assert.equal(parse('remind'), undefined);
    assert.equal(parse('-not money'), undefined);
});

test('scope prefixes are never quick entry', () => {
    for (const input of ['goal: 5000g', 'mål: 5000g by 2026-03-01', 'note: remind "x" fri', 'item: -5g']) assert.equal(parse(input), undefined);
});

test('an ambiguous or impossible date is not parsed', () => {
    assert.equal(parse('remind "DMF" 03/04 19:00'), undefined);
    assert.equal(parse('goal 5000g by 03-04-2026'), undefined);
    assert.equal(parse('goal 5000g by 2026-02-30'), undefined);
});

test('English reminder, goal and farm lines prefill their action', () => {
    assert.deepEqual(parse('remind "DMF" fri 19:00'), { kind: 'reminder', text: 'DMF', dueText: '2026-01-16T19:00' });
    assert.deepEqual(parse('goal 5000g by 2026-03-01'), { kind: 'goldGoal', name: '', copper: 50000000, deadline: '2026-03-01' });
    assert.deepEqual(parse('farm 45m 120g felwood'), {
        kind: 'farmSession', startText: '2026-01-14T09:15', endText: '2026-01-14T10:00', copper: 1200000, note: 'felwood',
    });
});

test('Bokmål keywords parse', () => {
    assert.deepEqual(parse('påminn "DMF" fredag 19:00'), { kind: 'reminder', text: 'DMF', dueText: '2026-01-16T19:00' });
    assert.deepEqual(parse('mål 5000g innen 2026-03-01'), { kind: 'goldGoal', name: '', copper: 50000000, deadline: '2026-03-01' });
});
