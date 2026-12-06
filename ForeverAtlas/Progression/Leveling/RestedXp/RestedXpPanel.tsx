// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatRange } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../progressionShared';
import { RestedXpAlt, RestedXpInWorkspace } from './RestedXp';
import { restedXpText } from './restedXpText';

const marked = (rows: RestedXpAlt[], mark: 'likelyFull' | 'wasting', locale?: string) =>
    new Intl.ListFormat(locale).format(rows.filter(row => row.forecast?.[mark]).map(row => String(row.name)));

const RestedXpTable = ({ rows }: { rows: RestedXpAlt[] }) => {
    const text = useTranslation(restedXpText);
    const { fill, instant, locale } = useMessageFormat();
    const count = (value: number) => Number(value).toLocaleString(locale);
    return <TableContainer>
        <Table size='small' aria-label={text.title} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>{text.character}</TableCell>
                    <TableCell>{text.logout}</TableCell>
                    <TableCell>{text.observed}</TableCell>
                    <TableCell>{text.estimate}</TableCell>
                    <TableCell>{text.samples}</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {rows.map(row => <TableRow key={row.id.toString()}>
                    <TableCell component='th' scope='row'>{String(row.name)} <DemoChip isDemo={row.isDemo} /></TableCell>
                    <TableCell>
                        {row.logoutAt ? instant(row.logoutAt) : text.unknown}
                        {row.logoutAt && <Typography variant='caption' component='div' color='text.secondary'>
                            {row.wasResting == null ? text.restingUnknown : row.wasResting ? text.resting : text.notResting}
                        </Typography>}
                    </TableCell>
                    <TableCell>
                        {row.restedXpAtLogout == null ? text.unknown : fill(text.xp, { xp: count(row.restedXpAtLogout) })}
                        {row.xpMaxAtLogout != null && <Typography variant='caption' component='div' color='text.secondary'>
                            {fill(text.xpMax, { xp: count(row.xpMaxAtLogout) })}
                        </Typography>}
                    </TableCell>
                    <TableCell>{row.forecast ? fill(text.xp, {
                        xp: formatRange(count(row.forecast.low), count(row.forecast.high), locale),
                    }) : text.unknown}</TableCell>
                    <TableCell>{count(row.pairs)}</TableCell>
                </TableRow>)}
            </TableBody>
        </Table>
    </TableContainer>;
};

export const RestedXpPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(restedXpText);
    const { fill, locale } = useMessageFormat();
    const [result] = RestedXpInWorkspace.use({ workspaceId });
    const rows = result.data?.alts ?? [];
    const suggested = rows.find(row => row.id.toString() === result.data?.suggestedAltId?.toString());
    const reason = suggested?.forecast?.wasting ? text.reasonWasting : suggested?.forecast?.likelyFull ? text.reasonFull : text.reasonBank;
    return <Panel title={text.title}>
        <Typography variant='body2'>{text.intro}</Typography>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={rows.length === 0} emptyMessage={text.empty}>
            <Typography variant='body2'><strong>{text.nextHour}:</strong> {suggested ? <>
                {String(suggested.name)} <DemoChip isDemo={suggested.isDemo} />. {reason}
            </> : text.noPick}</Typography>
            <Typography variant='body2'><strong>{text.likelyFull}:</strong> {marked(rows, 'likelyFull', locale) || text.noneFlagged}</Typography>
            <Typography variant='body2'><strong>{text.wasting}:</strong> {marked(rows, 'wasting', locale) || text.noneFlagged}</Typography>
            <RestedXpTable rows={rows} />
            {result.data && <Typography variant='caption' color='text.secondary'>{fill(text.method, { count: result.data.minimumPairs })}</Typography>}
        </QueryState>
        <Typography variant='caption' color='text.secondary'>{text.limits}</Typography>
    </Panel>;
};
