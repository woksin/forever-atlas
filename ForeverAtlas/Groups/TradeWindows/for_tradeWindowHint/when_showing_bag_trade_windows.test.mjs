import assert from 'node:assert/strict';
import { test } from 'node:test';
import { formatTradeWindowHint, tradeWindowHintText } from '../tradeWindowHint.ts';

const text = tradeWindowHintText.forLocale('en');
const readAt = new Date(2026, 5, 1, 21, 4);
const now = new Date(readAt.getTime() + 12 * 60_000);
const endsIn = seconds => ({ readAt, estimatedEndsAt: new Date(now.getTime() + seconds * 1000) });
const hintFor = windows => formatTradeWindowHint(windows, now, text, 'en-GB');

for (const seconds of [-1, 0]) {
    test(`hides the window with ${seconds}s remaining`, () => {
        assert.equal(hintFor([endsIn(seconds)]), undefined);
    });
}

test('shows unknown when there is no observed window', () => {
    assert.equal(hintFor([]), text.unknown);
});

test('shows the remaining time and bag read time for the soonest open window', () => {
    const hint = hintFor([endsIn(5400), endsIn(-1), endsIn(4320)]);
    assert.match(hint, /~1h 12m .*21:04/);
});
