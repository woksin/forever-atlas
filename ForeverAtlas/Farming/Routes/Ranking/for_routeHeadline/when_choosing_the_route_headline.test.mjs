// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { chooseRouteHeadline, routeAlternatives, routeBasis } from '../routeHeadline.ts';

const route = (id, rank, measuredSessions = 0, isSyntheticFixture = false) => ({ routeId: id, rank, measuredSessions, isSyntheticFixture });
const routes = [route('c', 3), route('a', 1), route('b', 2), route('d', 4), route('e', 5), route('f', 6)];

test('the top-ranked route leads until another is chosen', () => {
    assert.equal(chooseRouteHeadline(routes, undefined).routeId, 'a');
    assert.equal(chooseRouteHeadline(routes, 'c').routeId, 'c');
    assert.equal(chooseRouteHeadline(routes, 'gone').routeId, 'a');
    assert.equal(chooseRouteHeadline([], undefined), undefined);
});

test('alternatives are the next four in rank order', () => {
    assert.deepEqual(routeAlternatives(routes, 'a').map(r => r.routeId), ['b', 'c', 'd', 'e']);
});

for (const [name, candidate, demo, expected] of [
    ['demo is an example', route('a', 1, 5), true, 'example'],
    ['fixture is an example', route('a', 1, 5, true), false, 'example'],
    ['own sessions count', route('a', 1, 2), false, 'sessions'],
    ['no sessions is benchmark only', route('a', 1, 0), false, 'benchmark'],
]) {
    test(`basis: ${name}`, () => {
        assert.equal(routeBasis(candidate, demo).kind, expected);
    });
}
