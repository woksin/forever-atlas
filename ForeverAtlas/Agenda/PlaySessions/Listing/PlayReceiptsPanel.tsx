// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Paper, Stack, Typography } from '@mui/material';
import { Fragment, ReactNode } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { dateInZone } from '../../Week/weekItems';
import { PlayReceiptsInWorkspace } from './Listing';
import { playReceiptsText } from './playReceiptsText';

type PlaySessionReceipt = ReturnType<typeof PlayReceiptsInWorkspace.use>[0]['data'][number]['receipt'];
type SessionReputationChange = NonNullable<PlaySessionReceipt['reputation']>[number];

const measurements = [
    ['coin', (row: PlaySessionReceipt) => row.coinCopper],
    ['xp', row => row.xpDelta],
    ['level', row => row.levelDelta],
    ['bags', row => row.bagItemDelta],
    ['durability', row => row.durabilityDelta],
    ['deaths', row => row.deaths],
    ['played', row => row.playedTime?.seconds],
] as const satisfies ReadonlyArray<readonly [string, (row: PlaySessionReceipt) => number | null | undefined]>;

type FactionTotal = { factionId: number; name?: string | null; points?: bigint; standing?: bigint };
const add = (left: bigint | undefined, right: number | null | undefined): bigint | undefined =>
    right == null ? left : (left ?? 0n) + BigInt(right);

const sumFactions = (rows: SessionReputationChange[]): FactionTotal[] => {
    const factions = new Map<number, FactionTotal>();
    for (const change of rows) {
        const prior = factions.get(change.factionId);
        factions.set(change.factionId, { factionId: change.factionId, name: prior?.name ?? change.name,
            points: add(prior?.points, change.points), standing: add(prior?.standing, change.standing) });
    }
    return [...factions.values()];
};

const Details = ({ rows }: { rows: [string, ReactNode][] }) => (
    <Box component='dl' sx={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1.5fr)', gap: 0.5, my: 1 }}>
        {rows.map(([label, value]) => <Fragment key={label}>
            <Typography component='dt' variant='body2' color='text.secondary'>{label}</Typography>
            <Typography component='dd' variant='body2' sx={{ m: 0, overflowWrap: 'anywhere' }}>{value}</Typography>
        </Fragment>)}
    </Box>
);

export const PlayReceiptsPanel = ({ workspaceId, now, timeZone }: { workspaceId: Guid; now: Date; timeZone: string }) => {
    const text = useTranslation(playReceiptsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [query] = PlayReceiptsInWorkspace.use({ workspaceId });
    const sessions = [...query.data].sort((left, right) => +new Date(right.receipt.endedAt) - +new Date(left.receipt.endedAt));
    const today = dateInZone(now, timeZone);
    const tonight = sessions.filter(row => dateInZone(new Date(row.receipt.endedAt), timeZone) === today && +new Date(row.receipt.endedAt) <= +now);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone });
    const timestamp = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', timeZone });
    const number = new Intl.NumberFormat(locale);
    const signed = new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' });
    const range = (from: Date | string, to: Date | string): string => fillTemplate(text.range, { from: timestamp.format(new Date(from)), to: timestamp.format(new Date(to)) });

    const measure = (key: typeof measurements[number][0], amount: bigint | undefined): string => {
        if (amount === undefined) return text.unobserved;
        if (key === 'played') return fillTemplate(text.seconds, { amount: number.format(amount) });
        if (key === 'deaths') return number.format(amount);
        if (key !== 'coin') return signed.format(amount);
        // A single receipt fits in a safe integer; a sum across many alts need not.
        const absolute = amount < 0n ? -amount : amount;
        const sign = amount < 0n ? '−' : amount > 0n ? '+' : '';
        return `${sign}${number.format(absolute / 10000n)}g ${number.format(absolute / 100n % 100n)}s ${number.format(absolute % 100n)}c`;
    };

    const factionDetails = (factions: FactionTotal[] | undefined): ReactNode => {
        if (!factions) return text.unobserved;
        if (!factions.length) return text.noReputationChange;
        return <Box component='span' sx={{ display: 'block' }}>{factions.map(faction => <Box component='span' sx={{ display: 'block' }} key={faction.factionId}>
            {faction.name ?? fillTemplate(text.faction, { id: faction.factionId })}{' · '}
            {fillTemplate(text.points, { value: faction.points === undefined ? text.unobserved : signed.format(faction.points) })}{' · '}
            {fillTemplate(text.standing, { value: faction.standing === undefined ? text.unobserved : signed.format(faction.standing) })}
        </Box>)}</Box>;
    };

    const totalForTonight = (receipts: PlaySessionReceipt[], demo: boolean) => {
        const coverage = (value: ReactNode, seen: number) => seen > 0 && seen !== receipts.length
            ? <>{value} <Typography component='span' variant='caption' color='text.secondary'>
                {fillTemplate(text.coverage, { seen, total: receipts.length })}</Typography></> : value;
        const totals = measurements.map(([key, read]): [string, ReactNode] => {
            const values = receipts.map(read).filter((value): value is number => value != null);
            return [text[key], coverage(measure(key, values.length ? values.reduce((sum, value) => sum + BigInt(value), 0n) : undefined), values.length)];
        });
        const comparisons = receipts.flatMap(row => row.reputation == null ? [] : [row.reputation]);
        return <Paper key={String(demo)} variant='outlined' sx={{ p: 2 }}>
            <Typography component='h3' variant='subtitle1'>{text.tonight}{demo ? ` · ${text.demo}` : ''}</Typography>
            <Typography variant='body2' color='text.secondary'>{fillTemplate(text.tonightScope, { date: date.format(now), zone: timeZone })}</Typography>
            {!receipts.length ? <Typography variant='body2'>{text.noTonight}</Typography> : <Details rows={[
                ...totals,
                [text.reputation, coverage(factionDetails(comparisons.length ? sumFactions(comparisons.flat()) : undefined), comparisons.length)],
            ]} />}
        </Paper>;
    };

    return <Stack component='section' spacing={1} aria-label={text.title}>
        <Typography component='h2' variant='h6'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
        <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
            isEmpty={!sessions.length} emptyMessage={text.empty}>
            {[false, true].filter(demo => sessions.some(row => row.isDemo === demo))
                .map(demo => totalForTonight(tonight.filter(row => row.isDemo === demo).map(row => row.receipt), demo))}
            <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', lg: 'repeat(2, minmax(0, 1fr))' }, gap: 1 }}>
                {sessions.map(({ characterId, name, isDemo, receipt }) => <Paper component='article' variant='outlined' sx={{ p: 2 }} key={`${characterId}:${receipt.receiptId}`}>
                    <Typography component='h3' variant='subtitle1' sx={{ overflowWrap: 'anywhere' }}>{String(name)}{isDemo ? ` · ${text.demo}` : ''}</Typography>
                    <Typography variant='body2' color='text.secondary'>{range(receipt.startedAt, receipt.endedAt)}</Typography>
                    <Details rows={[
                        ...measurements.map(([key, read]): [string, ReactNode] => {
                            const amount = read(receipt);
                            const value = measure(key, amount == null ? undefined : BigInt(amount));
                            const played = key === 'played' ? receipt.playedTime : undefined;
                            return [text[key], played ? `${value} · ${range(played.from, played.to)}` : value];
                        }),
                        [text.reputation, factionDetails(receipt.reputation == null ? undefined : sumFactions(receipt.reputation))],
                    ]} />
                </Paper>)}
            </Box>
        </QueryState>
    </Stack>;
};
