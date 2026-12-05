// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { CurrencyTotalsInWorkspace } from '../Detail/Detail';

export const AccountCurrencyTotals = ({ workspaceId }: { workspaceId: Guid }) => {
    const { currencies: text, detail } = useTranslation(charactersText);
    const format = useMessageFormat();
    const heading = useId();
    const [result] = CurrencyTotalsInWorkspace.use({ workspaceId });
    const totals = result.data ?? [];

    return (
        <Paper component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0 }}>
            <Typography id={heading} component='h2' variant='h6'>{text.totalsTitle}</Typography>
            <Typography color='text.secondary'>{text.totalsNote}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={totals.length === 0} emptyMessage={text.noTotals}>
                <TableContainer role='region' aria-labelledby={heading} tabIndex={0}
                    sx={{ '& table td:first-of-type:not(:first-child)': { position: 'static' } }}>
                    <Table size='small' aria-labelledby={heading} sx={scrollTableSx}>
                        <TableHead><TableRow>
                            <TableCell scope='col'>{text.currency}</TableCell>
                            <TableCell scope='col'>{text.account}</TableCell>
                            <TableCell scope='col' align='right'>{text.total}</TableCell>
                            <TableCell scope='col'>{text.coverage}</TableCell>
                            <TableCell scope='col'>{text.age}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>
                            {totals.map(row => (
                                <TableRow key={JSON.stringify([row.accountAlias, row.region, row.ruleset, row.isDemo, row.currencyId])}>
                                    <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>
                                        {row.name?.trim() ? format.fill(text.namedId, { name: row.name, id: row.currencyId }) : format.fill(text.unnamedId, { id: row.currencyId })}
                                    </TableCell>
                                    <TableCell sx={{ overflowWrap: 'anywhere' }}>
                                        {row.accountAlias} · {row.region} / {row.ruleset}{row.isDemo && ` · ${detail.demoData}`}
                                    </TableCell>
                                    <TableCell align='right'>{format.number(row.quantity)}</TableCell>
                                    <TableCell>{format.fill(text.observedCount, { count: row.charactersObserved, total: row.charactersInScope })}</TableCell>
                                    <TableCell>
                                        {row.oldestObservedAt ? formatRelative(row.oldestObservedAt, undefined, format.locale) : text.undated}
                                        {row.oldestObservedAt && row.hasUndatedBalances && <Typography variant='body2'>{text.someUndated}</Typography>}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
