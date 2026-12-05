// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding } from '../../../Design/responsive';
import { formatSignedCopper } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CashDirection } from '../../CashDirection';
import { gdkpText } from '../gdkpText';
import { GdkpCashForm } from '../Recording/GdkpCashForm';
import { RemoveGdkpCashButton } from '../Removing/RemoveGdkpCashButton';
import { GdkpInWorkspace } from './Listing';
import type { GdkpCashRow, GdkpRaidWeek } from './Listing';

export const formatRaidDate = (date: string | Date, locale?: string) =>
    new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(date));

const GdkpWeeks = ({ weeks }: { weeks: GdkpRaidWeek[] }) => {
    const text = useTranslation(gdkpText);
    const { locale } = useMessageFormat();
    const gold = (amount: number) => formatSignedCopper(amount, true, locale);
    return (
        <>
            <Typography component='h3' variant='h3'>{text.weekly}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.weekNote}</Typography>
            <TableContainer>
                <CardTable size='small' aria-label={text.weekly}>
                    <TableHead><TableRow>{[text.week, text.received, text.paid, text.net].map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead>
                    <TableBody>
                        {weeks.map(week => <TableRow key={week.weekStart ? `${week.region}:${week.weekStart}` : 'unplaced'}>
                            <TableCell>{week.weekStart ? `${formatRaidDate(week.weekStart, locale)} · ${week.region}` : text.weekNotPlaced}</TableCell>
                            <TableCell>{gold(week.receivedCopper)}</TableCell>
                            <TableCell>{gold(-week.paidCopper)}</TableCell>
                            <TableCell>{gold(week.netCopper)}</TableCell>
                        </TableRow>)}
                    </TableBody>
                </CardTable>
            </TableContainer>
        </>
    );
};

const GdkpEntry = ({ workspaceId, characters, entry }: { workspaceId: string; characters: CharacterNames; entry: GdkpCashRow }) => {
    const text = useTranslation(gdkpText);
    const { locale } = useMessageFormat();
    const [editing, setEditing] = useState(false);
    const received = entry.direction === CashDirection.income;
    return (
        <>
            <TableRow>
                <TableCell>{formatRaidDate(entry.raidDate, locale)}</TableCell>
                <TableCell>{entry.raid}</TableCell>
                <TableCell>{characters.nameOf(entry.characterId)}</TableCell>
                <TableCell>{received ? text.received : text.paid}</TableCell>
                <TableCell>{formatSignedCopper(received ? entry.copper : -entry.copper, true, locale)}</TableCell>
                <TableCell>
                    <Button size='small' disabled={editing} onClick={() => setEditing(true)}>{text.edit}</Button>
                    {!editing && <RemoveGdkpCashButton workspaceId={workspaceId} entry={entry} />}
                </TableCell>
            </TableRow>
            {editing && <TableRow><TableCell colSpan={6}>
                <GdkpCashForm workspaceId={workspaceId} characters={characters} entry={entry} close={() => setEditing(false)} />
            </TableCell></TableRow>}
        </>
    );
};

export const GdkpLedgerPanel = ({ workspaceId, characters, characterId }: { workspaceId: string; characters: CharacterNames; characterId?: string }) => {
    const text = useTranslation(gdkpText);
    const [result] = GdkpInWorkspace.use({ workspaceId: Guid.parse(workspaceId), characterId: characterId ? Guid.parse(characterId) : undefined });
    return (
        <Paper variant='outlined' component='section' aria-labelledby='ledger-gdkp-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='ledger-gdkp-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            <GdkpCashForm key={characterId ?? 'account'} workspaceId={workspaceId} characters={characters} initialCharacterId={characterId} />
            <QueryState {...result} isEmpty={result.hasData && !result.data?.rows?.length} emptyMessage={text.empty}>
                {!!result.data?.rows?.length && <>
                    <GdkpWeeks weeks={result.data.weeks} />
                    <TableContainer>
                        <CardTable size='small' aria-label={text.entries}>
                            <TableHead><TableRow>{[text.date, text.raid, text.character, text.direction, text.amount, text.actions].map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead>
                            <TableBody>
                                {result.data.rows.map(entry => <GdkpEntry key={entry.id.toString()} workspaceId={workspaceId} characters={characters} entry={entry} />)}
                            </TableBody>
                        </CardTable>
                    </TableContainer>
                </>}
            </QueryState>
        </Paper>
    );
};
