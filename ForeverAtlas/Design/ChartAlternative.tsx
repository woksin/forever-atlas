// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { chartText } from './chartText';
import { fillTemplate } from '../Localization/fillTemplate';
import './Primitives.css';

export interface ChartAlternativeProps {
    /** What the chart shows; names the group and the table. */
    label: string;
    /** The text summary (see `summarizeSeries`). Always visible, so it works for screen readers and at any zoom. */
    summary: string;
    /** Column headings of the table of the points the chart draws. */
    columns: readonly string[];
    /** One array of already formatted cells per drawn point. */
    rows: readonly (readonly string[])[];
    /** Text added after the summary, for example the forecast range or a note about gaps. */
    note?: string;
    /** Starts with the table in place of the chart, for a chart too wide for the screen; the button swaps them. */
    tableFirst?: boolean;
    children: ReactNode;
}

/** Rows rendered at most; the latest ones are kept. */
const maxRows = 200;

/**
 * Wraps a chart with a text summary and a keyboard-reachable "show as table" toggle. The chart keeps its own
 * `role='img'` label; the group is described by the summary.
 */
export const ChartAlternative = ({ label, summary, columns, rows, note, tableFirst = false, children }: ChartAlternativeProps) => {
    const text = useTranslation(chartText);
    const [choice, setChoice] = useState<boolean>();
    const showTable = choice ?? (tableFirst && rows.length > 0);
    const id = useId();
    const summaryId = `${id}-summary`;
    const tableId = `${id}-table`;
    const shown = rows.slice(-maxRows);

    return (
        <div role='group' aria-label={label} aria-describedby={summaryId} className='atlas-chart-alternative'>
            {!(tableFirst && showTable) && children}
            <p id={summaryId} className='atlas-text-body'>{summary}{note ? ` ${note}` : ''}</p>
            {rows.length > 0 && (
                <Button size='small' variant='outline' className='atlas-chart-alternative__toggle' aria-pressed={showTable} aria-expanded={showTable} aria-controls={tableId}
                    label={showTable ? (tableFirst ? text.showChart : text.hideTable) : text.showTable} onClick={() => setChoice(!showTable)} />
            )}
            <div id={tableId}>
                {showTable && (
                    <>
                        <div className='atlas-chart-alternative__scroll' tabIndex={0} role='region' aria-label={fillTemplate(text.tableOf, { label })}>
                            <table className='atlas-chart-alternative__table'>
                                <thead><tr>{columns.map(column => <th key={column} scope='col'>{column}</th>)}</tr></thead>
                                <tbody>
                                    {shown.map((row, index) => (
                                        <tr key={index}>
                                            {row.map((cell, cellIndex) => cellIndex === 0
                                                ? <th key={cellIndex} scope='row' data-label={columns[cellIndex] || undefined}>{cell}</th>
                                                : <td key={cellIndex} data-none={(tableFirst && cell === '—') || undefined} data-label={columns[cellIndex] || undefined}>{cell}</td>)}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                        {rows.length > shown.length && <span className='atlas-text-caption atlas-text-secondary'>{fillTemplate(text.tableLimit, { shown: shown.length, total: rows.length })}</span>}
                    </>
                )}
            </div>
        </div>
    );
};
