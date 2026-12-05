// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { CurrencyBalancesOnCharacter } from '../Detail/Detail';

export const CurrencyBalancesPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const { currencies: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const heading = useId();
    const [result] = CurrencyBalancesOnCharacter.use({ workspaceId, id: characterId });
    const snapshot = result.data;
    const hasBalances = snapshot?.completeness !== SectionCompleteness.unknown && !!snapshot?.balances?.length;
    const age = snapshot?.observedAt ? formatRelative(snapshot.observedAt, undefined, format.locale) : text.undated;

    return (
        <Paper component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0 }}>
            <Typography id={heading} component='h2' variant='h6'>{text.title}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={!hasBalances}
                emptyMessage={snapshot?.completeness === SectionCompleteness.complete ? format.fill(text.knownEmpty, { age }) : text.noBalances}>
                <Typography color='text.secondary'>{format.fill(text.provenance, { age, source: snapshot?.source ?? text.unknown })}</Typography>
                {snapshot?.completeness === SectionCompleteness.partial && <Typography color='text.secondary'>{text.partial}</Typography>}
                <TableContainer role='region' aria-labelledby={heading} tabIndex={0}
                    sx={{ '& table td:first-of-type:not(:first-child)': { position: 'static' } }}>
                    <Table size='small' aria-labelledby={heading} sx={scrollTableSx}>
                        <TableHead><TableRow>
                            <TableCell scope='col'>{text.currency}</TableCell>
                            <TableCell scope='col' align='right'>{text.quantity}</TableCell>
                            <TableCell scope='col' align='right'>{text.maximum}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>
                            {snapshot?.balances?.map(balance => (
                                <TableRow key={balance.currencyId}>
                                    <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>
                                        {balance.name?.trim() ? format.fill(text.namedId, { name: balance.name, id: balance.currencyId }) : format.fill(text.unnamedId, { id: balance.currencyId })}
                                    </TableCell>
                                    <TableCell align='right'>{format.number(balance.quantity)}</TableCell>
                                    <TableCell align='right'>{balance.maxQuantity == null ? text.unknown : format.number(balance.maxQuantity)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
