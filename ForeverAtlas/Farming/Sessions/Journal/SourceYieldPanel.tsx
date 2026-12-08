// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { FarmingTable } from '../../FarmingTable';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatRate, formatSignedCopper } from '../../money';
import type { FarmSessionView } from './Journal';
import { SourceYieldForSession } from './SourceYield';
import { sourceLabels, sourceYieldText } from './sourceYieldText';
import './SourceYieldPanel.css';

export const SourceYieldPanel = ({ session }: { session: FarmSessionView }) => {
    const [result] = SourceYieldForSession.use({ workspaceId: session.workspaceId, sessionId: session.id });
    const text = useTranslation(sourceYieldText);
    const locale = useLocale()?.formatLocale;
    const summary = result.isReady && result.hasData ? result.data : undefined;
    if (!summary || (!summary.capture && summary.rows.length === 0)) return null;
    const labels = sourceLabels(text);
    const now = new Date();
    const age = (value: Date | string) => formatRelative(new Date(value), now, locale);
    return <>
        <h3 className='source-yield-panel__title'>{text.title}</h3>
        <p className='source-yield-panel__note'>{text.note}</p>
        {summary.capture?.unverified && <p className='source-yield-panel__note'>{text.unverified}</p>}
        {summary.capture?.partial && <p className='source-yield-panel__note'>{text.partial}</p>}
        {summary.rows.length === 0 ? <p className='source-yield-panel__none'>{text.none}</p> : (
            <FarmingTable label={text.title}>
                <thead><tr>
                    <th scope='col'>{text.source}</th>
                    <th scope='col' className='farming-table__number'>{text.received}</th>
                    <th scope='col' className='farming-table__number'>{text.unpriced}</th>
                    <th scope='col' className='farming-table__number'>{text.coin}</th>
                    <th scope='col' className='farming-table__number'>{text.estimate}</th>
                    <th scope='col'>{text.evidence}</th>
                </tr></thead>
                <tbody>{summary.rows.map(row => (
                    <tr key={row.sourceKind}>
                        <th scope='row'>{labels.get(row.sourceKind) ?? text.unknown}</th>
                        <td className='farming-table__number'>{row.receivedUnits.toLocaleString(locale)}</td>
                        <td className='farming-table__number'>{row.unpricedUnits.toLocaleString(locale)}</td>
                        <td className='farming-table__number'>{formatSignedCopper(row.lootedCopper, false, locale)}</td>
                        <td className='farming-table__number'>
                            {formatRate(row.lowCopperPerHour, text.unknown, locale)}
                            {row.highCopperPerHour != null && row.highCopperPerHour !== row.lowCopperPerHour && `–${formatRate(row.highCopperPerHour, text.unknown, locale)}`}
                        </td>
                        <td>
                            {row.oldestAskAt && <div>{fillTemplate(text.askAge, { when: age(row.oldestAskAt) })}</div>}
                            {row.oldestVendorFloorAt && <div>{fillTemplate(text.floorAge, { when: age(row.oldestVendorFloorAt) })}</div>}
                        </td>
                    </tr>
                ))}</tbody>
            </FarmingTable>
        )}
    </>;
};
