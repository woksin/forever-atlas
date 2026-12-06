// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { useId } from 'react';
import { CardTable } from '../../../Design/CardTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { PerformancePoint } from './Reading';
import { performanceText } from './performanceText';

type ContextPoint = Pick<PerformancePoint, 'equipment' | 'spec' | 'uses'>;

const ContextCells = ({ equipment, spec, uses }: ContextPoint) => {
    const text = useTranslation(performanceText);
    const format = useMessageFormat();
    const age = (at: Date) => format.fill(text.contextAt, { when: format.instant(at) });
    return <>
        <TableCell>{equipment ? <>
            <div>{format.fill(text.itemLevelDetail, { level: format.number(equipment.averageItemLevel, 1), slots: equipment.observedSlots })}</div>
            <Typography variant='caption' color='text.secondary'>{age(equipment.observedAt)}</Typography>
        </> : text.notObserved}</TableCell>
        <TableCell>{spec ? <>
            {spec.name && <div>{spec.name}</div>}
            {spec.pointsByTree.map(tree => <div key={tree.index}>{format.fill(text.treePoints, {
                index: tree.index, points: tree.points ?? text.notObserved,
            })}</div>)}
            <Typography variant='caption' color='text.secondary'>{age(spec.observedAt)}</Typography>
        </> : text.notObserved}</TableCell>
        <TableCell>{uses.length ? uses.map(use => <div key={use.itemId}>{format.fill(text.itemUse, {
            id: use.itemId, count: use.count,
        })}</div>) : text.notObserved}</TableCell>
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
        <Typography id={labelId} variant='body2'>{format.fill(text.sampleSize, { count: points.length })}</Typography>
        <CardTable size='small' aria-labelledby={labelId}>
            <TableHead><TableRow>{[text.date, text.duration, text.damage, text.healing, text.damageTaken, text.deaths, text.itemLevel, text.talents, text.uses]
                .map(label => <TableCell key={label} scope='col'>{label}</TableCell>)}</TableRow></TableHead>
            <TableBody>{points.map(point => {
                const row = point.encounter;
                return <TableRow key={`${row.encounterId}/${new Date(row.endedAt).getTime()}`}>
                    <TableCell component='th' scope='row'>{format.instant(row.endedAt)}</TableCell>
                    <TableCell>{format.fill(text.seconds, { value: format.number(row.durationSeconds, 1) })}</TableCell>
                    <TableCell>{amountAndRate(row.damageDone, point.damagePerSecond)}</TableCell>
                    <TableCell>{amountAndRate(row.healingDone, point.healingPerSecond)}</TableCell>
                    <TableCell>{metric(row.damageTaken)}</TableCell>
                    <TableCell>{metric(row.deaths)}</TableCell>
                    <ContextCells equipment={point.equipment} spec={point.spec} uses={point.uses} />
                </TableRow>;
            })}</TableBody>
        </CardTable>
    </>;
};
