// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatSignedCopper } from '../../money';
import { FarmingTable } from '../../FarmingTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ObservedCoinMovement } from './ObservedCoinMovement';
import { CoinWindowKind } from './CoinWindowKind';
import { coinMovementText } from './coinMovementText';
import './CoinMovementPanel.css';

export const CoinMovementPanel = ({ movement }: { movement: ObservedCoinMovement }) => {
    const text = useTranslation(coinMovementText);
    const { locale } = useMessageFormat();
    const causes = [
        [CoinWindowKind.vendor, text.vendor], [CoinWindowKind.mailbox, text.mailbox], [CoinWindowKind.trade, text.trade],
        [CoinWindowKind.auctionHouse, text.auctionHouse], [CoinWindowKind.questTurnIn, text.questTurnIn],
        ...(movement.rows.some(row => row.kind === CoinWindowKind.loot) ? [[CoinWindowKind.loot, text.loot] as const] : []),
        [CoinWindowKind.other, text.other],
    ] as const;
    return <>
        <h3 className='coin-movement-panel__title'>{text.title}</h3>
        <p className='coin-movement-panel__note'>{text.note} {movement.partial && text.partial}</p>
        <FarmingTable label={text.title}>
            <thead><tr>
                <th scope='col'>{text.window}</th><th scope='col' className='farming-table__number'>{text.goldIn}</th><th scope='col' className='farming-table__number'>{text.goldOut}</th>
            </tr></thead>
            <tbody>{causes.map(([kind, label]) => {
                const row = movement.rows.find(row => row.kind === kind);
                const amount = (copper: number | undefined) => copper != null || !movement.partial
                    ? formatSignedCopper(copper ?? 0, false, locale) : text.unknown;
                return <tr key={kind}>
                    <th scope='row'>{label}</th>
                    <td className='farming-table__number'>{amount(row?.inCopper)}</td>
                    <td className='farming-table__number'>{amount(row?.outCopper)}</td>
                </tr>;
            })}</tbody>
        </FarmingTable>
    </>;
};
