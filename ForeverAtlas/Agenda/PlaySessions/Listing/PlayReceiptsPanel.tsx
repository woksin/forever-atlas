// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Fragment, ReactNode } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { dateInZone } from '../../Week/weekItems';
import { PlayReceiptsInWorkspace } from './Listing';
import { playReceiptsText } from './playReceiptsText';
import '../../agenda.css';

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
    <dl className='agenda-definitions'>
        {rows.map(([label, value]) => <Fragment key={label}>
            <dt className='agenda-text agenda-text--small agenda-secondary'>{label}</dt>
            <dd className='agenda-text agenda-text--small agenda-definitions__value'>{value}</dd>
        </Fragment>)}
    </dl>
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
        return <span className='agenda-block'>{factions.map(faction => <span className='agenda-block' key={faction.factionId}>
            {faction.name ?? fillTemplate(text.faction, { id: faction.factionId })}{' · '}
            {fillTemplate(text.points, { value: faction.points === undefined ? text.unobserved : signed.format(faction.points) })}{' · '}
            {fillTemplate(text.standing, { value: faction.standing === undefined ? text.unobserved : signed.format(faction.standing) })}
        </span>)}</span>;
    };

    const totalForTonight = (receipts: PlaySessionReceipt[], demo: boolean) => {
        const coverage = (value: ReactNode, seen: number) => seen > 0 && seen !== receipts.length
            ? <>{value} <span className='agenda-caption agenda-secondary'>
                {fillTemplate(text.coverage, { seen, total: receipts.length })}</span></> : value;
        const totals = measurements.map(([key, read]): [string, ReactNode] => {
            const values = receipts.map(read).filter((value): value is number => value != null);
            return [text[key], coverage(measure(key, values.length ? values.reduce((sum, value) => sum + BigInt(value), 0n) : undefined), values.length)];
        });
        const comparisons = receipts.flatMap(row => row.reputation == null ? [] : [row.reputation]);
        return <Surface as='div' key={String(demo)} className='agenda-panel agenda-panel--card'>
            <h3 className='agenda-heading agenda-heading--sub'>{text.tonight}{demo ? ` · ${text.demo}` : ''}</h3>
            <p className='agenda-text agenda-text--small agenda-secondary'>{fillTemplate(text.tonightScope, { date: date.format(now), zone: timeZone })}</p>
            {!receipts.length ? <p className='agenda-text agenda-text--small'>{text.noTonight}</p> : <Details rows={[
                ...totals,
                [text.reputation, coverage(factionDetails(comparisons.length ? sumFactions(comparisons.flat()) : undefined), comparisons.length)],
            ]} />}
        </Surface>;
    };

    return <section aria-label={text.title} className='agenda-stack agenda-stack--tight'>
        <h2 className='agenda-heading'>{text.title}</h2>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.intro}</p>
        <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
            isEmpty={!sessions.length} emptyMessage={text.empty}>
            {[false, true].filter(demo => sessions.some(row => row.isDemo === demo))
                .map(demo => totalForTonight(tonight.filter(row => row.isDemo === demo).map(row => row.receipt), demo))}
            <div className='agenda-cards'>
                {sessions.map(({ characterId, name, isDemo, receipt }) => <Surface as='article' className='agenda-panel agenda-panel--card' key={`${characterId}:${receipt.receiptId}`}>
                    <h3 className='agenda-heading agenda-heading--sub agenda-wrap'>{String(name)}{isDemo ? ` · ${text.demo}` : ''}</h3>
                    <p className='agenda-text agenda-text--small agenda-secondary'>{range(receipt.startedAt, receipt.endedAt)}</p>
                    <Details rows={[
                        ...measurements.map(([key, read]): [string, ReactNode] => {
                            const amount = read(receipt);
                            const value = measure(key, amount == null ? undefined : BigInt(amount));
                            const played = key === 'played' ? receipt.playedTime : undefined;
                            return [text[key], played ? `${value} · ${range(played.from, played.to)}` : value];
                        }),
                        [text.reputation, factionDetails(receipt.reputation == null ? undefined : sumFactions(receipt.reputation))],
                    ]} />
                </Surface>)}
            </div>
        </QueryState>
    </section>;
};
