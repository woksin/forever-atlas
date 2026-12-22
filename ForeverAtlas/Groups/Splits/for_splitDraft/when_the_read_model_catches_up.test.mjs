import assert from 'node:assert/strict';
import test from 'node:test';
import { settleSplitDraft } from '../splitDraft.ts';

test('keeps an unfinished edit even when the stored value matches', () => {
    const draft = { value: '15' };
    assert.equal(settleSplitDraft(draft, '15', Object.is), draft);
});

test('keeps a saved draft until the submitted value is read, then follows later changes', () => {
    const saved = { value: '015', submission: { value: '15', storedBefore: '10' } };
    assert.equal(settleSplitDraft(saved, '10', Object.is), saved);
    const settled = settleSplitDraft(saved, '15', Object.is);
    assert.equal(settled, undefined);
    assert.equal(settleSplitDraft(settled, '20', Object.is), undefined);
});

test('gives way to a newer change from elsewhere that arrives before the submitted value is read', () => {
    const saved = { value: '15', submission: { value: '15', storedBefore: '10' } };
    assert.equal(settleSplitDraft(saved, '20', Object.is), undefined);
});
