import assert from 'node:assert/strict';
import test from 'node:test';
import { isValidZone, parseCoordinate } from '../placeNoteDraft.ts';

for (const [text, expected] of [['', undefined], ['  ', undefined], ['45.5', 45.5], ['45,5', 45.5], ['.5', 0.5], ['100', 100]]) {
    test(`coordinate "${text}" is accepted`, () => assert.equal(parseCoordinate(text), expected));
}

for (const text of ['abc', '100.1', '-1', '1;2']) {
    test(`coordinate "${text}" is refused`, () => assert.ok(Number.isNaN(parseCoordinate(text))));
}

for (const [zone, expected] of [['Elwynn Forest', true], ['', false], ['a|b', false], ['a;b', false], ['reset', false], ['list zones', false], ['#note', false], ['x'.repeat(161), false]]) {
    test(`zone "${zone.slice(0, 12)}" is ${expected ? 'accepted' : 'refused'}`, () => assert.equal(isValidZone(zone), expected));
}
