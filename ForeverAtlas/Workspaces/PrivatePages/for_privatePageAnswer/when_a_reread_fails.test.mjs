import assert from 'node:assert/strict';
import test from 'node:test';
import { privatePageAnswer } from '../privatePageAnswer.ts';

const success = { isReady: true, isAuthorized: true, isSuccess: true, isPerforming: false, data: ['last answer'] };
const failed = { ...success, isSuccess: false, data: undefined };
const key = 'workspace/item/raid';
const { kept } = privatePageAnswer(key, success);

test('shows the last answer with the failure, keeps it during retry, and replaces it on recovery', () => {
    const reread = privatePageAnswer(key, failed, kept);
    assert.equal(reread.answer, success);
    assert.equal(reread.rereadFailed, true);

    const retry = privatePageAnswer(key, { ...failed, isPerforming: true }, reread.kept);
    assert.equal(retry.answer, success);
    assert.equal(retry.rereadFailed, false);

    const newer = { ...success, data: ['new answer'] };
    const recovered = privatePageAnswer(key, newer, retry.kept);
    assert.equal(privatePageAnswer(key, failed, recovered.kept).answer, newer);
});

test('never substitutes a saved answer for a first read, changed request, or refused read', () => {
    const refused = { ...failed, isAuthorized: false };
    for (const [request, current, previous] of [
        [key, failed, undefined],
        ['other workspace/item/raid', failed, kept],
        ['workspace/other item/raid', failed, kept],
        ['workspace/item/other raid', failed, kept],
        [key, refused, kept],
    ]) {
        const next = privatePageAnswer(request, current, previous);
        assert.equal(next.answer, current);
        assert.equal(next.rereadFailed, false);
        assert.equal(next.kept, undefined);
    }
});
