import assert from 'node:assert/strict';
import { test } from 'node:test';
import { councilReadiness, councilRequest } from '../councilReadiness.ts';

const now = new Date('2026-12-23T23:30:00Z');
const profile = (memberId, validUntil, expired = false) => ({ memberId, validUntil, expired });

test('each member is in exactly one state', () => {
    const members = ['none', 'past', 'today', 'seventh', 'eighth'].map(id => ({ id, label: id }));
    const profiles = [profile('past', '2026-12-22', true), profile('today', '2026-12-23'),
        profile('seventh', '2026-12-30'), profile('eighth', '2026-12-31')];
    const { missing, expired, expiring, current } = councilReadiness({ members, profiles }, now);
    const ids = rows => rows.map(row => row.memberId);
    assert.deepEqual([missing.map(row => row.id), ids(expired), ids(expiring), ids(current)],
        [['none'], ['past'], ['today', 'seventh'], ['eighth']]);
});

test('the message carries member labels only when they are passed in', () => {
    for (const locale of ['en', 'nb']) {
        const message = councilRequest(locale);
        assert.doesNotMatch(message, /\{names\}|Tank Dave/);
        assert.ok(councilRequest(locale, ['Tank Dave', 'Sella']).startsWith(message));
        assert.match(councilRequest(locale, ['Tank Dave', 'Sella']), /Tank Dave, Sella/);
    }
});
