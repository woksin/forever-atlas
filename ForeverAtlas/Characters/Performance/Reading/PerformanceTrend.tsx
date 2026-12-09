// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useId } from 'react';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { PerformancePoint } from './Reading';
import { performanceText } from './performanceText';
import './PerformancePanel.css';

type ContextPoint = Pick<PerformancePoint, 'equipment' | 'spec' | 'uses'>;

const ContextCells = ({ equipment, spec, uses }: ContextPoint) => {
    const text = useTranslation(performanceText);
    const format = useMessageFormat();
    const age = (at: Date) => format.fill(text.contextAt, { when: format.instant(at) });
    return <>
        <td>{equipment ? <>
            <div>{format.fill(text.itemLevelDetail, { level: format.number(equipment.averageItemLevel, 1), slots: equipment.observedSlots })}</div>
            <span className='performance-panel__caption'>{age(equipment.observedAt)}</span>
        </> : text.notObserved}</td>
        <td>{spec ? <>
            {spec.name && <div>{spec.name}</div>}
            {spec.pointsByTree.map(tree => <div key={tree.index}>{format.fill(text.treePoints, {
                index: tree.index, points: tree.points ?? text.notObserved,
            })}</div>)}
            <span className='performance-panel__caption'>{age(spec.observedAt)}</span>
        </> : text.notObserved}</td>
        <td>{uses.length ? uses.map(use => <div key={use.itemId}>{format.fill(text.itemUse, {
            id: use.itemId, count: use.count,
        })}</div>) : text.notObserved}</td>
    </>;
};

/** Dated measurements in chronological order, with unknowns distinct from observed zeroes. */
export const PerformanceTrend = ({ points }: { points: readonly PerformancePoint[] }) => {
    const text = useTranslation(performanceText);
    const format = useMessageFormat();
    const labelId = useId();
    const metric = (value?: number | null) => value == null ? text.notObserved : format.number(value);
    const amountAndRate = (total?: number | null, rate?: number | null) => total == null ? text.notObserved :
        `${metric(total)} / ${rate == null ? text.notObserved : format.number(rate, 1)}`;
    return <>
        <p id={labelId} className='performance-panel__text'>{format.fill(text.sampleSize, { count: points.length })}</p>
        <NativeCardTable aria-labelledby={labelId}>
            <thead><tr>{[text.date, text.duration, text.damage, text.healing, text.damageTaken, text.deaths, text.itemLevel, text.talents, text.uses]
                .map(label => <th key={label} scope='col'>{label}</th>)}</tr></thead>
            <tbody>{points.map(point => {
                const row = point.encounter;
                return <tr key={`${row.encounterId}/${new Date(row.endedAt).getTime()}`}>
                    <th scope='row'>{format.instant(row.endedAt)}</th>
                    <td className='performance-panel__number'>{format.fill(text.seconds, { value: format.number(row.durationSeconds, 1) })}</td>
                    <td className='performance-panel__number'>{amountAndRate(row.damageDone, point.damagePerSecond)}</td>
                    <td className='performance-panel__number'>{amountAndRate(row.healingDone, point.healingPerSecond)}</td>
                    <td className='performance-panel__number'>{metric(row.damageTaken)}</td>
                    <td className='performance-panel__number'>{metric(row.deaths)}</td>
                    <ContextCells equipment={point.equipment} spec={point.spec} uses={point.uses} />
                </tr>;
            })}</tbody>
        </NativeCardTable>
    </>;
};
