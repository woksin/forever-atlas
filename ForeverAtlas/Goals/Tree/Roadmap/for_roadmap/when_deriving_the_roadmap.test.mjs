// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildRoadmap } from '../roadmap.ts';

const day = number => new Date(Date.UTC(2026, 11, number));
const goal = (id, dependsOn = [], extra = {}) => ({ id, name: id, done: false, dependsOn, projectedFrom: day(2), projectedTo: day(4), ...extra });

test('A → B → C wins over a shorter chain and an equally long chain with an earlier finish', () => {
    const roadmap = buildRoadmap([
        goal('Y', ['X']), goal('C', ['B'], { projectedTo: day(8) }), goal('D', [], { projectedTo: day(9) }),
        goal('Z', ['Y']), goal('B', ['A']), goal('A'), goal('X'),
    ]);

    assert.deepEqual(roadmap.criticalPath, ['A', 'B', 'C']);
});

test('a dependency cycle suppresses the path and bottleneck but leaves the roadmap rows', () => {
    const roadmap = buildRoadmap([goal('A', ['B']), goal('B', ['A'], { projectedTo: undefined }), goal('C')]);

    assert.equal(roadmap.hasCycle, true);
    assert.deepEqual(roadmap.criticalPath, []);
    assert.equal(roadmap.bottleneck, undefined);
    assert.deepEqual(roadmap.rows.map(row => row.id).sort(), ['A', 'B', 'C']);
});

test('a goal with unknown pace stays in the roadmap but does not join or bridge the estimated path', () => {
    const roadmap = buildRoadmap([goal('A'), goal('B', ['A'], { projectedTo: undefined }), goal('C', ['B'], { projectedTo: day(9) })]);

    assert.deepEqual(roadmap.criticalPath, ['C']);
    assert.equal(roadmap.rows.at(-1).id, 'B');
    assert.equal(roadmap.rows.at(-1).range, undefined);
    assert.deepEqual(roadmap.rows.at(-1).dependsOn, ['A']);
});

test('a completed prerequisite does not appear as a row or block the open goal', () => {
    const roadmap = buildRoadmap([goal('A', [], { done: true }), goal('B', ['A'])]);

    assert.deepEqual(roadmap.rows.map(({ id, dependsOn }) => ({ id, dependsOn })), [{ id: 'B', dependsOn: [] }]);
    assert.deepEqual(roadmap.criticalPath, ['B']);
    assert.equal(roadmap.bottleneck, undefined);
});

test('the bottleneck counts distinct downstream goals and breaks ties by smallest ID', () => {
    const roadmap = buildRoadmap([
        goal('Z'), goal('P', ['Z']), goal('Q', ['Z']), goal('R', ['P', 'Q']),
        goal('A', [], { projectedFrom: undefined, projectedTo: undefined }), goal('B', ['A']), goal('C', ['B']), goal('D', ['C']),
    ]);

    assert.deepEqual(roadmap.bottleneck, { id: 'A', count: 3 });
});
