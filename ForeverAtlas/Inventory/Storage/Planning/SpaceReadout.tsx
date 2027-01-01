// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { useTranslation } from '@cratis/arc.react';
import { formatCopper } from '../../../Design/format';
import { KnowledgeChip, observedLabel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { FamilySlots, SpaceAction, SpacePlan, SpaceReading } from './Planning';
import { spacePlanText } from './spacePlanText';
import '../../inventory.css';
import './SpaceReadout.css';

const SpaceFamilyTable = ({ rows, section }: { rows: readonly FamilySlots[]; section: 'bags' | 'bank' }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const families: Readonly<Record<string, string>> = text.families;
    return (
        <div className='inventory-scroll'>
            <table className='inventory-table inventory-table--fit inventory-space-table' aria-label={text.headings[section]}>
                <thead><tr>
                    <th scope='col'>{text.family}</th>
                    <th scope='col' className='inventory-table__end'>{text.free}</th>
                    <th scope='col' className='inventory-table__end'>{text.total}</th>
                </tr></thead>
                <tbody>{rows.map(row => <tr key={row.family}>
                    <th scope='row'>
                        {families[row.family] ?? text.unknown}
                        {row.isPartial && <span className='inventory-caption inventory-caption--plain inventory-caption--block'>{text.partial}</span>}
                    </th>
                    <td className='inventory-table__end'>{row.free == null ? text.unknown : format.number(row.free)}</td>
                    <td className='inventory-table__end'>{row.total == null ? text.unknown : format.number(row.total)}</td>
                </tr>)}</tbody>
            </table>
        </div>
    );
};

const SpaceRows = ({ reading, section }: { reading: SpaceReading; section: 'bags' | 'bank' }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const sources: Readonly<Record<string, string>> = text.sources;
    const rows = reading.families.filter(row => row.total !== 0);
    return <div className='inventory-space-column'>
        <h4 className='inventory-title'>{text.headings[section]}</h4>
        <div className='inventory-row'>
            <KnowledgeChip knowledge={reading.knowledge} />
            <span className='inventory-caption inventory-caption--plain'>{observedLabel(reading.observedAt ?? undefined, format.locale)}</span>
            {reading.source && <span className='inventory-caption inventory-caption--plain'>{sources[reading.source] ?? reading.source}</span>}
        </div>
        {rows.length > 0 && <SpaceFamilyTable rows={rows} section={section} />}
    </div>;
};

const ActionRow = ({ action }: { action: SpaceAction }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const kinds: Readonly<Record<string, string>> = text.kinds;
    const sources: Readonly<Record<string, string>> = text.sources;
    return <li className='inventory-space-action'>
        <p className='inventory-title'>
            {kinds[action.kind] ?? text.unknown}: {action.itemName ?? format.fill(text.item, { id: action.itemId })}
        </p>
        <p className='inventory-body'>{format.fill(text.impact, { quantity: action.quantity, count: action.slots })}</p>
        {action.destination && <p className='inventory-body'>{format.fill(text.dest, { name: action.destination })}</p>}
        {['junk', 'vendor', 'post'].includes(action.kind) && <p className='inventory-body'>
            {format.fill(action.kind === 'post' ? text.auctionValue : text.vendorValue, {
                value: action.valueCopper == null ? text.unknown : formatCopper(action.valueCopper, format.locale),
            })}
        </p>}
        {action.valueObservedAt && <span className='inventory-caption'>
            {format.fill(text.priceEvidence, { source: action.valueSource ? sources[action.valueSource] ?? action.valueSource : text.unknown,
                time: format.instant(action.valueObservedAt) })}
        </span>}
    </li>;
};

export const SpaceReadout = ({ plan }: { plan: SpacePlan }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const [emptyChoice, setEmptyChoice] = useState<boolean>();
    const zeroFamilies = (['bags', 'bank'] as const)
        .map(section => ({ section, rows: plan[section].families.filter(row => row.total === 0) }))
        .filter(({ rows }) => rows.length > 0);
    const actions = useRowWindow(plan.actions, 3);
    return <>
        <h3 className='inventory-heading'>{text.capacity}</h3>
        <div className='inventory-space-columns'>
            <SpaceRows reading={plan.bags} section='bags' />
            <SpaceRows reading={plan.bank} section='bank' />
        </div>
        {zeroFamilies.length > 0 && <FoldedSection title={text.zeroFamilies} level='h3' choice={emptyChoice} onChoose={setEmptyChoice}>
            <div className='inventory-space-columns'>
                {zeroFamilies.map(({ section, rows }) => <div className='inventory-space-column' key={section}>
                    <h4 className='inventory-title'>{text.headings[section]}</h4>
                    <SpaceFamilyTable rows={rows} section={section} />
                </div>)}
            </div>
        </FoldedSection>}
        <h3 className='inventory-heading'>{text.actions}</h3>
        <p className='inventory-body inventory-secondary'>
            {format.fill(text.itemsObserved, { time: plan.itemsObservedAt ? format.instant(plan.itemsObservedAt) : text.unknown })}
        </p>
        {plan.actions.length === 0 ? <p role='status' className='inventory-body'>
            {plan.hasCurrentItems ? text.noActions : text.noCurrentItems}
        </p> : <>
            <ol className='inventory-space-actions'>
                {actions.shown.map(action => <ActionRow key={`${action.kind}-${action.itemId}-${action.valueSource}-${action.valueObservedAt}`} action={action} />)}
            </ol>
            <RowWindowFooter rows={actions} />
        </>}
    </>;
};
