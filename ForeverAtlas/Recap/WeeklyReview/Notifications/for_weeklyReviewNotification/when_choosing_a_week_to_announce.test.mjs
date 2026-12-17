import assert from 'node:assert/strict';
import test from 'node:test';
import { lastEndedReviewWeek, weeklyReviewCandidateKey } from '../weeklyReviewNotification.ts';

test('the first day of an ISO week offers the completed week, even across the year boundary', () => {
    const today = '2026-01-05';
    const week = lastEndedReviewWeek(today);
    assert.deepEqual(week, { start: '2025-12-29', end: '2026-01-04' });
    assert.equal(weeklyReviewCandidateKey(today, week, false), '2025-12-29');
    assert.equal(weeklyReviewCandidateKey('2026-01-11', week, false), '2025-12-29');
});

for (const [description, today, alreadyShown] of [
    ['already shown', '2026-01-05', true],
    ['still in progress on its final day', '2026-01-04', false],
]) {
    test(`offers no candidate for a week ${description}`, () => {
        assert.equal(weeklyReviewCandidateKey(today, { start: '2025-12-29', end: '2026-01-04' }, alreadyShown), undefined);
    });
}
