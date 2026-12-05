// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Chip, MenuItem, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { TrainingBudgetLine } from '../../Training/Assistant/TrainingAssistantPanel';
import { LevelingInvestmentForCharacter, type InvestmentOption } from './Investment';
import { investmentText } from './investmentText';

const dictionaryLabel = (dictionary: Record<string, string>, key: string, fallback: string) => dictionary[key] ?? fallback;

const walletCoverage = (covered: boolean | null | undefined, text: ReturnType<typeof investmentText.forLocale>) =>
    covered == null ? text.unknown : covered ? text.covered : text.short;

const InvestmentRow = ({ row }: { row: InvestmentOption }) => {
    const text = useTranslation(investmentText);
    const { fill, locale, number } = useMessageFormat();
    const owned = row.evidence === 'ownedGear';
    return <TableRow>
        <TableCell component='th' scope='row'>
            {row.name ?? (row.itemId == null ? text.unknown : fill(text.item, { id: row.itemId }))}{row.rank && ` · ${row.rank}`}
            <Typography variant='caption' color='text.secondary' component='div'>
                {dictionaryLabel(text.evidence, row.evidence, text.unknown)}
                {row.observedAt && ` · ${fill(text.seen, { age: formatRelative(row.observedAt, undefined, locale) })}`}
            </Typography>
        </TableCell>
        <TableCell>{row.benefit == null ? text.unknown : fill(row.kind === 'bags' ? text.slots : text.score, { amount: number(row.benefit) })}</TableCell>
        <TableCell>{owned ? '—' : row.costCopper == null ? text.unknown : formatCopper(row.costCopper, locale)}</TableCell>
        <TableCell>{owned ? '—' : walletCoverage(row.covered, text)}</TableCell>
        <TableCell>{owned ? '—' : row.replaceDays == null ? text.unknown : number(row.replaceDays)}</TableCell>
        <TableCell>{dictionaryLabel(text.verdicts, row.verdict, text.unknown)}</TableCell>
    </TableRow>;
};

const InvestmentRows = ({ options }: { options: InvestmentOption[] }) => {
    const text = useTranslation(investmentText);
    return <>{Object.entries(text.kinds).map(([kind, title]) => {
        const rows = options.filter(option => option.kind === kind);
        return <Stack key={kind} spacing={0.5}>
            <Typography variant='subtitle1' component='h3'>{title}</Typography>
            {rows.length === 0 ? <Typography color='text.secondary'>{text.empty}</Typography> : <TableContainer>
                <Table size='small' aria-label={title} sx={scrollTableSx}>
                    <TableHead><TableRow>{Object.values(text.columns).map(column => <TableCell key={column}>{column}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{rows.map(row => <InvestmentRow key={JSON.stringify([row.name, row.rank, row.itemId])} row={row} />)}</TableBody>
                </Table>
            </TableContainer>}
        </Stack>;
    })}</>;
};

export const LevelingInvestmentPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [horizonDays, setHorizonDays] = useState(7);
    const text = useTranslation(investmentText);
    const { fill, locale, number } = useMessageFormat();
    const [result] = LevelingInvestmentForCharacter.use({ workspaceId, characterId, horizonDays });
    const [data] = result.data;
    const rate = (value?: number | null) => value == null ? text.unknown : `${value < 0 ? '−' : ''}${formatCopper(Math.abs(value), locale)}`;
    return <Panel title={text.title}>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data} emptyMessage={text.none}>
            {data && <Stack spacing={2}>
                {data.isDemo && <Chip sx={{ alignSelf: 'start' }} variant='outlined' label={text.demo} />}
                <TrainingBudgetLine budget={data.budget} />
                <Typography variant='body2'>{fill(text.pace, { low: rate(data.lowNetCopperPerDay), high: rate(data.highNetCopperPerDay) })}</Typography>
                <TextField select size='small' label={text.horizon} value={horizonDays} onChange={event => setHorizonDays(Number(event.target.value))} sx={{ alignSelf: { sm: 'start' }, minWidth: { sm: '16rem' } }}>
                    {[1, 7, 14, 30].map(days => <MenuItem key={days} value={days}>{number(days)}</MenuItem>)}
                </TextField>
                <Typography variant='body2' color='text.secondary'>{text.method}</Typography>
                <Typography variant='body2' color='text.secondary'>{text.sources}</Typography>
                <InvestmentRows options={data.options} />
            </Stack>}
        </QueryState>
    </Panel>;
};
