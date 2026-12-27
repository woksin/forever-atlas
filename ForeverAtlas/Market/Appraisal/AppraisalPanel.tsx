// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface, TextArea } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { FarmTimeCostLabel } from '../../Farming/Routes/Ranking/FarmTimeCostLabel';
import { useFarmTimeCost } from '../../Farming/Routes/Ranking/useFarmTimeCost';
import { ItemLabel, useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip, FreshnessChip } from '../MarketChips';
import { ScreenerPricesInWorkspace } from '../Prices/Current/Screener';
import { useMarketFormat } from '../useMarketFormat';
import { appraise, maxAppraisalLines } from './appraise';
import { appraisalText } from './appraisalText';
import '../../Agenda/agenda.css';

/** A throwaway appraisal of pasted items from observed asks; the pasted text and result live only in this component. */
export const AppraisalPanel = ({ workspaceId, marketKey, isDemo }: { workspaceId: Guid; marketKey: string; isDemo: boolean }) => {
    const text = useTranslation(appraisalText);
    const { format, price } = useMarketFormat();
    const names = useItemNames(workspaceId);
    const [result] = ScreenerPricesInWorkspace.use({ workspaceId, marketKey });
    const [pasted, setPasted] = useState('');

    const prices = useMemo(() => new Map(result.data
        .filter(row => row.marketKey === marketKey && row.isFixture === isDemo).map(row => [row.itemId, row])), [result.data, marketKey, isDemo]);
    const catalog = useMemo(() => {
        const idByName = new Map<string, number>();
        const ambiguous = new Set<string>();
        const nameById = new Map<number, string>();
        const addName = (itemId: number, name: string | undefined) => {
            if (!name || nameById.has(itemId)) return;
            nameById.set(itemId, name);
            const key = name.trim().toLowerCase();
            if (idByName.has(key) && idByName.get(key) !== itemId) ambiguous.add(key);
            idByName.set(key, itemId);
        };
        for (const [itemId, { name }] of names) addName(itemId, name);
        // Items seen in this market but not in the workspace catalog (for example fixture or provider prices) are still pasteable by name.
        for (const [itemId, row] of prices) addName(itemId, row.itemName);
        ambiguous.forEach(key => idByName.delete(key));
        return { idByName, nameById, askById: new Map([...prices].map(([id, row]) => [id, row.askCopper])) };
    }, [names, prices]);
    const appraisal = useMemo(() => appraise(pasted, catalog), [pasted, catalog]);
    const farmTimeFor = useFarmTimeCost(workspaceId, appraisal.totalCopper > 0);
    const id = 'appraisal-paste';

    return <Surface as='section' aria-labelledby='appraisal-title' className='shopping-lists__panel'>
        <div className='shopping-lists__stack'>
            <h2 id='appraisal-title' className='shopping-lists__title'>{text.title}</h2>
            <p className='shopping-lists__secondary'>{text.help}</p>
            <div className='shopping-lists__field'>
                <label htmlFor={id}>{text.paste}</label>
                <TextArea id={id} className='shopping-lists__textarea' rows={6} value={pasted} onChange={setPasted} />
            </div>
            {appraisal.skippedLines > 0 && <p role='status'>{format.fill(text.skipped, { count: appraisal.skippedLines, max: maxAppraisalLines })}</p>}
            {appraisal.rows.length > 0 && <>
                <div role='status'>
                    <strong>{format.fill(text.total, { price: price(appraisal.totalCopper) })}</strong>
                    <div>{appraisal.withoutValue > 0
                        ? format.fill(text.partial, { count: appraisal.withoutValue, rows: appraisal.rows.length })
                        : text.complete}</div>
                    <FarmTimeCostLabel label={farmTimeFor(appraisal.totalCopper)} />
                </div>
                <table>
                    <thead><tr>
                        <th scope='col'>{text.item}</th><th scope='col'>{text.quantity}</th>
                        <th scope='col'>{text.unit}</th><th scope='col'>{text.value}</th>
                    </tr></thead>
                    <tbody>{appraisal.rows.map(row => {
                        const observation = prices.get(row.itemId);
                        return <tr key={row.itemId}>
                            <th scope='row'><ItemLabel itemId={row.itemId} names={names} fallback={row.name} /></th>
                            <td>{row.quantity}</td>
                            <td>{row.unitCopper == null ? text.noAsk : price(row.unitCopper)}
                                {observation && row.unitCopper != null && <>
                                    {' '}<small>{format.fill(text.source, { provider: observation.providerId })}</small>
                                    {' '}<FreshnessChip observedAt={observation.observedAt} factType={observation.factType} />
                                    {observation.isFixture && <FixtureChip />}
                                </>}
                            </td>
                            <td>{row.valueCopper == null ? '—' : price(row.valueCopper)}</td>
                        </tr>;
                    })}</tbody>
                </table>
            </>}
            {appraisal.unmatched.length > 0 && <div>
                <h3 className='agenda-heading agenda-heading--sub'>{format.fill(text.unmatched, { count: appraisal.unmatched.length })}</h3>
                <p className='shopping-lists__secondary'>{text.unmatchedHelp}</p>
                <ul>{appraisal.unmatched.map((line, index) => <li key={index}>{line}</li>)}</ul>
            </div>}
        </div>
    </Surface>;
};
