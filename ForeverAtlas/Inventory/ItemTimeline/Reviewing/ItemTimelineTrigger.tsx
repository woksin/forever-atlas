// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dialog } from '@cratis/components/Dialogs';
import { Dropdown } from '@cratis/components/Dropdown';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemTimelineForItem, type ItemTimelineRow, type ItemTimelineSeries } from './Reviewing';
import { ItemTimelineEvidenceKind } from './ItemTimelineEvidenceKind';
import { ItemTimelineLocation } from './ItemTimelineLocation';
import { itemTimelineText } from './itemTimelineText';
import '../../inventory.css';

interface ItemTimelineTriggerProps {
    workspaceId: Guid;
    itemId: number;
    label: string;
}

export const ItemTimelineTrigger = ({ workspaceId, itemId, label }: ItemTimelineTriggerProps) => {
    const text = useTranslation(itemTimelineText);
    const [open, setOpen] = useState(false);
    return (
        <>
            <Button size='small' variant='ghost' aria-haspopup='dialog' onClick={() => setOpen(true)}>{text.title}</Button>
            {open && <ItemTimelineDialog key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} label={label} close={() => setOpen(false)} />}
        </>
    );
};

const seriesKey = (series: ItemTimelineSeries) => JSON.stringify([series.observedCharacterId.toString(), series.location, series.source]);

const ItemTimelineDialog = ({ workspaceId, itemId, label, close }: ItemTimelineTriggerProps & { close: () => void }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    const titleId = useId();
    const [selectedKey, setSelectedKey] = useState<string>();
    const [result] = ItemTimelineForItem.use({ workspaceId, itemId });
    const data = result.data[0];
    const timeline = data?.workspaceId?.toString() === workspaceId.toString() && data?.itemId === itemId ? data : undefined;
    const series = timeline?.series ?? [];
    const selected = series.find(entry => seriesKey(entry) === selectedKey) ?? series[0];
    const labelFor = (entry: ItemTimelineSeries) => {
        const named = entry.realm ? format.fill(text.realm, { character: entry.character, realm: entry.realm }) : entry.character;
        return format.fill(text.series, {
            character: entry.alias ? format.fill(text.alias, { character: named, alias: entry.alias }) : named,
            location: text.locations[ItemTimelineLocation[entry.location] as keyof typeof text.locations] ?? text.unknown,
            source: entry.source,
        });
    };
    return (
        <Dialog title={format.fill(text.heading, { item: label })} width='min(900px, 100vw)' dismissable closeAriaLabel={text.close}
            buttons={<Button variant='ghost' onClick={close}>{text.close}</Button>} onClose={() => close()}>
            {timeline?.isDemo && <p className='inventory-body inventory-note' role='note'>{text.demo}</p>}
            <QueryState {...result} hasData={result.hasData} isEmpty={!selected} emptyMessage={text.empty}>
                {selected && timeline && (
                    <div className='inventory-grid inventory-grid--roomy'>
                        <p className='inventory-body inventory-secondary'>{format.fill(text.note, { limit: timeline.sampleLimit })}</p>
                        <div className='inventory-field inventory-field--select'>
                            <label className='inventory-field__label' id={`${titleId}-series-label`} htmlFor={`${titleId}-series`}>{text.chooseSeries}</label>
                            <Dropdown<string | null> id={`${titleId}-series`} aria-labelledby={`${titleId}-series-label`} placeholder=''
                                value={seriesKey(selected)} onChange={value => { if (value != null) setSelectedKey(value); }}
                                options={series.map(entry => ({ value: seriesKey(entry), label: labelFor(entry) }))} />
                        </div>
                        <NativeCardTable aria-label={labelFor(selected)}>
                            <thead><tr>{text.columns.map(column => <th scope='col' key={column}>{column}</th>)}</tr></thead>
                            <tbody>{selected.rows.map(row => <TimelineRow key={new Date(row.at).toISOString()} row={row} />)}</tbody>
                        </NativeCardTable>
                    </div>
                )}
            </QueryState>
        </Dialog>
    );
};

const TimelineRow = ({ row }: { row: ItemTimelineRow }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    const count = row.conflicting ? text.conflict : row.quantity == null ? text.unknown
        : row.completeness === SectionCompleteness.partial ? format.fill(text.partial, { quantity: row.quantity }) : format.number(row.quantity);
    const changed = row.delta != null && row.delta !== 0;
    const comparison = row.delta == null || !row.comparedWith ? text.noComparison
        : format.fill(changed ? text.change : text.unchanged, {
            at: format.instant(row.comparedWith),
            delta: `${row.delta > 0 ? '+' : ''}${format.number(row.delta)}`,
        });
    return (
        <tr>
            <th scope='row'>{format.instant(row.at)}</th>
            <td>{count}</td>
            <td>{comparison}</td>
            <td>
                {changed && <TimelineEvidence row={row} />}
            </td>
        </tr>
    );
};

const TimelineEvidence = ({ row }: { row: ItemTimelineRow }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    return (
        <div>
            <p className='inventory-body inventory-strong'>{row.hasPossibleMatch ? text.possible : text.unexplained}</p>
            {row.evidence.length > 0 && <ul className='inventory-evidence'>
                {row.evidence.map((evidence, index) => (
                    <li className={evidence.isPossibleMatch ? 'inventory-body inventory-strong' : 'inventory-body'} key={index}>
                        {format.fill(evidence.quantity == null ? text.evidence : text.evidenceWithQuantity, {
                            kind: text.kinds[ItemTimelineEvidenceKind[evidence.kind] as keyof typeof text.kinds] ?? text.unknownEvidence,
                            at: format.instant(evidence.at),
                            quantity: evidence.quantity ?? '',
                        })}
                    </li>
                ))}
            </ul>}
            {row.moreEvidence > 0 && <span className='inventory-caption inventory-caption--plain'>{format.fill(text.more, { count: row.moreEvidence })}</span>}
        </div>
    );
};
