// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { DeathSummaryInWorkspace, type RecentCharacterDeath } from './DeathSummary';
import { deathMapText } from './deathMapText';

interface Bucket {
    key: string | number;
    label: string;
    count: number;
}

const Distribution = ({ title, buckets, formatCount }: {
    title: string;
    buckets: Bucket[];
    formatCount: (count: number) => string;
}) => <div>
    <h3 className='recap-heading'>{title}</h3>
    <ul className='recap-rows'>
        {buckets.map(({ key, label, count }) => <li key={key}>{label}: {formatCount(count)}</li>)}
    </ul>
</div>;

const RecentDeaths = ({ rows, locale }: { rows: RecentCharacterDeath[]; locale: string }) => {
    const text = useTranslation(deathMapText);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    return <div>
        <h3 className='recap-heading'>{text.recent}</h3>
        <ol className='recap-rows'>{rows.map(({ characterId, name, isHardcore, death }) => <li key={`${characterId}:${death.recordId}`}>
            <strong>{name}</strong>{isHardcore && <> <Tag severity='warn' value={text.hardcore} /></>}{' · '}
            <time dateTime={death.at.toISOString()}>{date.format(death.at)}</time>{' · '}
            {fillTemplate(text.recentDeath, {
                zone: death.zone ?? text.zoneMissing,
                level: death.level == null ? text.levelMissing : fillTemplate(text.level, { level: death.level.toLocaleString(locale) }),
            })}
        </li>)}</ol>
    </div>;
};

export const DeathMapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(deathMapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [result] = DeathSummaryInWorkspace.use({ workspaceId });
    const { totalDeaths = 0, byZone = [], byLevelBand = [], deathsPerPlayedHour, recentDeaths = [], currentBandRisks = [], isDemo } = result.data ?? {};
    const numbers = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
    const percent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 });
    const list = new Intl.ListFormat(locale);
    const bandLabel = (start: number) => fillTemplate(text.levelBand, { start: numbers.format(Math.max(1, start)), end: numbers.format(start + 9) });
    const formatCount = (count: number) => totalDeaths < 5 ? numbers.format(count) : fillTemplate(text.distribution, {
        count: numbers.format(count), share: percent.format(count / totalDeaths),
    });

    return <Panel title={text.title}>
        <QueryState {...result} hasData={result.hasData}>
            {isDemo && <Tag severity='warn' value={text.demo} />}
            <p className='recap-text recap-muted'>{text.coverage}</p>
            <p className='recap-text'>{fillTemplate(text.rate, { rate: deathsPerPlayedHour == null ? text.unknown : numbers.format(deathsPerPlayedHour) })}</p>
            <p className='recap-text recap-muted'>{text.rateEvidence}</p>
            {totalDeaths === 0 ? <p className='recap-text'>{text.empty}</p> : <>
                <Distribution title={text.byZone} formatCount={formatCount}
                    buckets={byZone.map(({ zone, count }) => ({ key: zone == null ? 'unknown' : `zone:${zone}`, label: zone ?? text.zoneMissing, count }))} />
                <Distribution title={text.byLevelBand} formatCount={formatCount}
                    buckets={byLevelBand.map(({ startLevel, count }) => ({ key: startLevel ?? 'unknown', label: startLevel == null ? text.levelMissing : bandLabel(startLevel), count }))} />
                <RecentDeaths rows={recentDeaths} locale={locale} />
                <h3 className='recap-heading'>{text.currentBand}</h3>
                <p className='recap-text recap-muted'>{text.currentBandEvidence}</p>
                {currentBandRisks.length === 0 ? <p className='recap-text'>{text.noCurrentBand}</p> : <ul className='recap-rows'>
                    {currentBandRisks.map(({ characterId, name, isHardcore, startLevel, zones }) => <li key={characterId.toString()}>
                        <strong>{name}</strong>{isHardcore && <> <Tag severity='warn' value={text.hardcore} /></>}{' · '}
                        {bandLabel(startLevel)}{': '}{list.format(zones.map(({ zone, count }) =>
                            fillTemplate(text.riskZone, { zone: zone ?? text.zoneMissing, count: numbers.format(count) })))}
                    </li>)}
                </ul>}
            </>}
        </QueryState>
    </Panel>;
};
