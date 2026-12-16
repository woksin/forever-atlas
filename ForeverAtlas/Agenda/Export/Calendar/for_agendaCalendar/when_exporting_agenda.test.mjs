// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import ts from 'typescript';
import { agendaText } from '../../../agendaText.ts';
import { agendaCalendarText } from '../agendaCalendarText.ts';

// The suite uses Node's default strip-only mode. Transform only the generated enums used by this spec.
const enumModules = new Set([
    '../../../Resets/ResetCadence.ts', '../../../Timers/TimerKind.ts', '../../../Timers/TimerSource.ts',
    '../../../../Accounts/Import/SectionCompleteness.ts',
].map(path => new URL(path, import.meta.url).href));
const hook = registerHooks({ load(url, context, next) {
    if (!enumModules.has(url)) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { ResetCadence } = await import('../../../Resets/ResetCadence.ts');
const { TimerKind } = await import('../../../Timers/TimerKind.ts');
const { TimerSource } = await import('../../../Timers/TimerSource.ts');
const { agendaCalendarLines } = await import('../agendaCalendar.ts');
const { calendarEntries } = await import('../calendarEntries.ts');
hook.deregister();

const workspaceId = 'my-workspace';
const characterId = 'my-alt';
const now = new Date('2026-05-08T09:00:00Z');
const age = new Date('2026-05-04T09:00:00Z');
const early = new Date('2026-05-09T09:00:00Z');
const late = new Date('2026-05-10T10:00:00Z');
const reminder = (at, scope = workspaceId) => ({
    at, evidenceAt: age, title: 'Ask AnotherPlayer', reminder: { workspaceId: scope, id: `reminder-${scope}` },
});
const mail = {
    at: early, characterId, evidenceAt: age, mail: { workspaceId, characterId, isStale: true },
};
const lockout = {
    characterId, evidenceAt: age, state: 'unknown',
    timer: { workspaceId, characterId, id: 'lockout-id', kind: TimerKind.raidLockout, source: TimerSource.observed, provenance: 'AnotherPlayer' },
};
const cooldown = {
    at: early, characterId, evidenceAt: age, state: 'notReady',
    timer: { workspaceId, characterId, id: 'cooldown-id', kind: TimerKind.professionCooldown, source: TimerSource.manual },
};
const block = {
    workspaceId, id: 'block-id', title: 'AnotherPlayer', placedAt: age, day: '2026-05-09', startMinute: 1200, minutes: 60,
};
const window = {
    id: 'prep-id', details: { title: 'AnotherPlayer', startsAt: early, endsAt: late, leadHours: 2 },
};

const exportCalendar = (selected, snapshot, locale = 'en') => {
    const text = agendaCalendarText.forLocale(locale);
    const agenda = agendaText.forLocale(locale);
    const source = { workspaceId, now, regions: new Map([[characterId, 'EU']]), resets: [], items: [], blocks: [], windows: [], ...snapshot };
    return agendaCalendarLines(calendarEntries(source, text, agenda), {
        selected: new Set(selected), workspaceId, stamp: source.now, text, staleLabel: agenda.states.stale, locale,
    });
};

const fields = (lines, name) => lines.filter(line => line.startsWith(`${name}:`));

test('rescheduling a reminder updates its date under the same UID', () => {
    const before = exportCalendar(['reminder'], { items: [reminder(early)] });
    const after = exportCalendar(['reminder'], { items: [reminder(late)], now: early }, 'nb');
    assert.equal(fields(before, 'UID').length, 1);
    assert.deepEqual(fields(after, 'UID'), fields(before, 'UID'));
    assert.notDeepEqual(fields(after, 'DTSTART'), fields(before, 'DTSTART'));
});

test('an old mailbox snapshot names its source, age and stale status in the chosen language', () => {
    for (const [locale, relativeAge] of [['en', /4d ago/], ['nb', /4.*d/u]]) {
        const [description] = fields(exportCalendar(['mail'], { items: [mail] }, locale), 'DESCRIPTION');
        assert.match(description, relativeAge);
        assert.ok(description.startsWith(`DESCRIPTION:${agendaCalendarText.forLocale(locale).mailSource.split('{age}')[0]}`));
        assert.ok(description.endsWith(agendaText.forLocale(locale).states.stale));
        const [fresh] = fields(exportCalendar(['mail'], { items: [{ ...mail, mail: { ...mail.mail, isStale: false } }] }, locale), 'DESCRIPTION');
        assert.ok(!fresh.endsWith(agendaText.forLocale(locale).states.stale));
    }
});

test('exports only selected owned entries and dates an undated lockout with the character’s regional rule', () => {
    const snapshot = {
        items: [reminder(early), reminder(late, 'other-workspace'), mail, lockout, cooldown,
            { ...mail, mail: { ...mail.mail, characterId: 'other-character' } }],
        blocks: [block], windows: [window],
        resets: [{ cadence: ResetCadence.weekly, region: 'US', nextAt: early }, { cadence: ResetCadence.weekly, region: 'EU', nextAt: late }],
    };
    const allKinds = Object.keys(agendaCalendarText.forLocale('en').kinds);
    const all = exportCalendar(allKinds, snapshot);
    assert.equal(fields(all, 'UID').length, 6);
    assert.ok(!all.join('\n').includes('AnotherPlayer'));

    const selected = exportCalendar(['lockout', 'block', 'prep'], snapshot);
    assert.deepEqual(fields(selected, 'DTSTART'), ['DTSTART:20260510T100000Z', 'DTSTART:20260509T200000', 'DTSTART:20260509T070000Z']);
    assert.deepEqual(fields(selected, 'DTEND'), ['DTEND:20260509T210000', 'DTEND:20260510T100000Z']);
    assert.ok(fields(selected, 'DESCRIPTION')[0].includes(agendaCalendarText.forLocale('en').resetEstimate));
    assert.equal(fields(selected, 'UID').length, 3);
});
