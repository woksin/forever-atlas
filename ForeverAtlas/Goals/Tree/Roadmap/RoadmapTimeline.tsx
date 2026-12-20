// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { RoadmapRow } from './RoadmapRow';
import { roadmapText } from './roadmapText';
import './RoadmapTimeline.css';

const width = 856;
const labelX = 12;
const arrowX = 245;
const startX = 270;
const endX = width - 20;
const firstRowY = 77;
const rowHeight = 32;

const dateScale = (rows: readonly RoadmapRow[]) => {
    const dates = rows.flatMap(row => [row.range?.from, row.range?.to, row.deadline].filter(date => date != null));
    const lowest = Math.min(...dates);
    const highest = Math.max(...dates);
    const x = (time: number) => lowest === highest ? (startX + endX) / 2 : startX + (time - lowest) / (highest - lowest) * (endX - startX);
    return { x, ticks: dates.length === 0 ? [] : lowest === highest ? [lowest] : [lowest, highest] };
};

const arrow = (from: number, to: number, lane: number) => {
    const bend = labelX + 185 + lane * 8;
    const offset = from === to ? 7 : 0;
    return `M ${arrowX} ${from - offset} C ${bend} ${from - offset}, ${bend} ${to + offset}, ${arrowX} ${to + offset}`;
};

export const RoadmapTimeline = ({ rows, criticalPath, date }: {
    rows: readonly RoadmapRow[];
    criticalPath: readonly string[];
    date: (time: number) => string;
}) => {
    const text = useTranslation(roadmapText);
    const id = useId();
    const markerId = `${id}-arrow`;
    const clipId = `${id}-labels`;
    const pathIndex = new Map(criticalPath.map((goal, index) => [goal, index]));
    const known = rows.filter(row => row.range).length;
    const y = (index: number) => firstRowY + (index + (known > 0 && index >= known ? 1 : 0)) * rowHeight;
    const height = y(rows.length - 1) + rowHeight;
    const positions = new Map(rows.map((row, index) => [row.id, y(index)]));
    const { x, ticks } = dateScale(rows);
    return (
        <div className='roadmap-timeline' role='region' aria-label={text.timeline} tabIndex={0}>
            <svg className='roadmap-timeline__plot' role='img' aria-label={text.timeline} viewBox={`0 0 ${width} ${height}`}>
                <defs>
                    <marker id={markerId} viewBox='0 0 8 8' refX={8} refY={4} markerWidth={7} markerHeight={7} markerUnits='userSpaceOnUse' orient='auto'>
                        <path d='M 0 0 L 8 4 L 0 8 Z' fill='currentColor' />
                    </marker>
                    <clipPath id={clipId}><rect x={labelX} width={175} height={height} /></clipPath>
                </defs>
                {ticks.map((tick, index) => <text key={tick} x={x(tick)} y={24}
                    textAnchor={ticks.length === 1 ? 'middle' : index === 0 ? 'start' : 'end'}>{date(tick)}</text>)}
                {known > 0 && <text x={labelX} y={y(0) - 21} className='roadmap-timeline__lane'>{text.knownPace}</text>}
                {known < rows.length && <text x={labelX} y={y(known) - 21} className='roadmap-timeline__lane'>{text.unknownPace}</text>}
                {rows.map((row, index) => <g key={row.id} data-critical={pathIndex.has(row.id) || undefined}>
                    <text x={labelX} y={y(index)} dominantBaseline='middle' clipPath={`url(#${clipId})`} className='roadmap-timeline__label'>
                        <title>{row.name}</title>{row.name}
                    </text>
                    {row.range && <line className='roadmap-timeline__range' x1={x(row.range.from)} x2={x(row.range.to)} y1={y(index)} y2={y(index)}>
                        <title>{date(row.range.from)} – {date(row.range.to)}</title>
                    </line>}
                    {row.deadline != null && <path className='roadmap-timeline__deadline'
                        d={`M ${x(row.deadline)} ${y(index) + 6} l 5 5 -5 5 -5 -5 Z`}>
                        <title>{text.deadline}: {date(row.deadline)}</title>
                    </path>}
                    {row.dependsOn.map((prerequisite, dependencyIndex) => {
                        const prerequisiteStep = pathIndex.get(prerequisite);
                        const critical = prerequisiteStep != null && pathIndex.get(row.id) === prerequisiteStep + 1;
                        return <path key={prerequisite} className='roadmap-timeline__arrow' data-critical-link={critical || undefined}
                            d={arrow(positions.get(prerequisite)!, y(index), dependencyIndex % 4)} markerEnd={`url(#${markerId})`} />;
                    })}
                </g>)}
            </svg>
        </div>
    );
};
