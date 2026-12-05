// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatRate, formatSignedCopper } from '../../money';
import type { FarmSessionView } from './Journal';
import { SourceYieldForSession } from './SourceYield';
import { sourceLabels, sourceYieldText } from './sourceYieldText';

export const SourceYieldPanel = ({ session }: { session: FarmSessionView }) => {
    const [result] = SourceYieldForSession.use({ workspaceId: session.workspaceId, sessionId: session.id });
    const text = useTranslation(sourceYieldText);
    const locale = useLocale()?.formatLocale;
    const summary = result.data;
    if (!summary || (!summary.capture && summary.rows.length === 0)) return null;
    const labels = sourceLabels(text);
    const now = new Date();
    const age = (value: Date | string) => formatRelative(new Date(value), now, locale);
    return <>
        <Typography component='h3' variant='subtitle1'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        {summary.capture?.unverified && <Typography variant='body2' color='text.secondary'>{text.unverified}</Typography>}
        {summary.capture?.partial && <Typography variant='body2' color='text.secondary'>{text.partial}</Typography>}
        {summary.rows.length === 0 ? <Typography variant='body2'>{text.none}</Typography> : (
            <TableContainer><Table size='small' aria-label={text.title} sx={scrollTableSx}>
                <TableHead><TableRow>
                    <TableCell>{text.source}</TableCell>
                    <TableCell align='right'>{text.received}</TableCell>
                    <TableCell align='right'>{text.unpriced}</TableCell>
                    <TableCell align='right'>{text.coin}</TableCell>
                    <TableCell align='right'>{text.estimate}</TableCell>
                    <TableCell>{text.evidence}</TableCell>
                </TableRow></TableHead>
                <TableBody>{summary.rows.map(row => (
                    <TableRow key={row.sourceKind}>
                        <TableCell component='th' scope='row'>{labels.get(row.sourceKind) ?? text.unknown}</TableCell>
                        <TableCell align='right'>{row.receivedUnits.toLocaleString(locale)}</TableCell>
                        <TableCell align='right'>{row.unpricedUnits.toLocaleString(locale)}</TableCell>
                        <TableCell align='right'>{formatSignedCopper(row.lootedCopper, false, locale)}</TableCell>
                        <TableCell align='right'>
                            {formatRate(row.lowCopperPerHour, text.unknown, locale)}
                            {row.highCopperPerHour != null && row.highCopperPerHour !== row.lowCopperPerHour && `–${formatRate(row.highCopperPerHour, text.unknown, locale)}`}
                        </TableCell>
                        <TableCell>
                            {row.oldestAskAt && <div>{fillTemplate(text.askAge, { when: age(row.oldestAskAt) })}</div>}
                            {row.oldestVendorFloorAt && <div>{fillTemplate(text.floorAge, { when: age(row.oldestVendorFloorAt) })}</div>}
                        </TableCell>
                    </TableRow>
                ))}</TableBody>
            </Table></TableContainer>
        )}
    </>;
};
