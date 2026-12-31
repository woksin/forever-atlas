// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { auctionAssumptionText } from '../Assumptions/auctionAssumptionText';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Tag } from '@cratis/components/Display';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { isItemIdLabel } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { VendorCapturesForStock, type CapturedStackValue } from './VendorCaptures';
import { vendorCaptureText } from './vendorCaptureText';
import { FoldedSection } from '../../../Design/FoldedSection';
import '../Selling.css';

const StackValues = ({ row, now }: { row: CapturedStackValue; now: Date }) => {
    const text = useTranslation(vendorCaptureText);
    const format = useMessageFormat();
    const copper = (value: number | null | undefined) => value == null ? text.unknown
        : `${value < 0 ? '−' : ''}${formatCopper(Math.abs(value), format.locale)}`;
    const age = (at: Date | string | null | undefined) => at ? formatRelative(at, now, format.locale) : text.unknown;
    const item = isItemIdLabel(row.itemId, row.itemName)
        ? format.fill(text.itemId, { id: row.itemId }) : `${row.itemName} (#${row.itemId})`;
    return <tr>
        <th scope='row'>{item}</th>
        <td>{format.fill(text.holding, { character: row.characterName, location: row.location === 'bags' ? text.bags : text.bank, count: row.quantity })}
            {row.isBound && <span className='sell-caption'>{text.bound}</span>}
            {row.hasClaims && <span className='sell-caption'>{text.claims}</span>}
        </td>
        <td>{row.vendorUnitCopper == null ? text.unknown : format.fill(text.vendorAmount, { unit: copper(row.vendorUnitCopper), stack: copper(row.vendorStackCopper) })}
            <span className='sell-caption'>{age(row.observedAt)}{row.knowledge === 'stale' && ` · ${text.stale}`}</span>
        </td>
        <td>{row.auctionUnitCopper == null ? text.unknown : format.fill(text.auctionAmount, { unit: copper(row.auctionUnitCopper), net: copper(row.auctionNetCopper) })}
            {row.auctionUnitCopper != null && <span className='sell-caption'>{age(row.auctionObservedAt)}</span>}
            {row.vendorBeatsNet && <Tag severity='info' value={text.beatsNet} />}
        </td>
    </tr>;
};

/** One comparison for owned stacks. Market Deals still treats its separate auction flip candidates as purchases. */
export const VendorCapturePanel = ({ workspaceId, itemId, marketKey, folded = false }: {
    workspaceId: Guid; itemId?: number; marketKey?: string; folded?: boolean;
}) => {
    const [choice, onChoose] = useState<boolean>();
    const { label: feeAssumption } = useTranslation(auctionAssumptionText);
    const text = useTranslation(vendorCaptureText);
    const format = useMessageFormat();
    const args = { workspaceId, itemId, marketKey };
    const [result, refresh] = VendorCapturesForStock.use(args);
    const { revision } = useAccountRevision(workspaceId);
    useRefreshOn(revision, () => refresh(args));
    const report = result.isReady && result.hasData ? result.data : undefined;
    const rows = useRowWindow(report?.rows ?? []);
    const now = new Date();
    const failed = !result.isAuthorized || (!result.isSuccess && !result.isPerforming);
    const content = <>
        <p className='sell-secondary'>{text.notice}</p>
        <span className='sell-caption'>{feeAssumption}</span>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && report?.totalStacks === 0} emptyMessage={text.empty}>
            {report && report.totalStacks > 0 && <>
                <p className='sell-text'>{format.fill(text.coverage, { stacks: report.unknownStacks, units: report.unknownUnits, total: report.totalStacks })}</p>
                <NativeCardTable aria-label={text.title} regionClassName='sell-table-region'>
                    <thead><tr>{text.headings.map(label => <th key={label} scope='col'>{label}</th>)}</tr></thead>
                    <tbody>{rows.shown.map(row => <StackValues key={`${row.characterId}:${row.location}:${row.stackNumber}`} row={row} now={now} />)}</tbody>
                </NativeCardTable>
                <RowWindowFooter rows={rows} />
                {report.rows.length < report.totalStacks && <span className='sell-caption'>{format.fill(text.limited, { count: report.rows.length })}</span>}
            </>}
        </QueryState>
    </>;
    if (!folded) return <section className='sell-section'><h3 className='sell-title'>{text.title}</h3>{content}</section>;
    return <FoldedSection level='h3' choice={choice} onChoose={onChoose} sign={failed ? 'problem' : undefined}
        title={report ? `${text.title} (${format.number(report.totalStacks)})` : text.title}>{content}</FoldedSection>;
};
