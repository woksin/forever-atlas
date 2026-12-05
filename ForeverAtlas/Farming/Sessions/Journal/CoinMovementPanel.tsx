// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatSignedCopper } from '../../money';
import { scrollTableSx } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ObservedCoinMovement } from './ObservedCoinMovement';
import { CoinWindowKind } from './CoinWindowKind';
import { coinMovementText } from './coinMovementText';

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
        <Typography component='h3' variant='subtitle1'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.note} {movement.partial && text.partial}</Typography>
        <TableContainer><Table size='small' aria-label={text.title} sx={scrollTableSx}>
            <TableHead><TableRow>
                <TableCell>{text.window}</TableCell><TableCell align='right'>{text.goldIn}</TableCell><TableCell align='right'>{text.goldOut}</TableCell>
            </TableRow></TableHead>
            <TableBody>{causes.map(([kind, label]) => {
                const row = movement.rows.find(row => row.kind === kind);
                const amount = (copper: number | undefined) => copper != null || !movement.partial
                    ? formatSignedCopper(copper ?? 0, false, locale) : text.unknown;
                return <TableRow key={kind}>
                    <TableCell component='th' scope='row'>{label}</TableCell>
                    <TableCell align='right'>{amount(row?.inCopper)}</TableCell>
                    <TableCell align='right'>{amount(row?.outCopper)}</TableCell>
                </TableRow>;
            })}</TableBody>
        </Table></TableContainer>
    </>;
};
