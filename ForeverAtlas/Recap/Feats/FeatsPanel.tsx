// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { AtlasLink } from '../../Design/AtlasLink';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { ShareCardButton } from '../../Exporting/Cards/ShareCardDialog';
import { fillTemplate } from '../../Localization/fillTemplate';
import { containsVisitInstant, formatInZone } from '../recapPeriod';
import { FeatsInWorkspace } from './Feats';
import type { AtlasFeat, FeatTier } from './Feats';
import { FeatGroup } from './FeatGroup';
import { FeatId } from './FeatId';
import { FeatMedal } from './FeatMedal';
import { featsText } from './featsText';

const groupKeys = {
    [FeatGroup.progression]: 'progression', [FeatGroup.explorer]: 'explorer', [FeatGroup.survivor]: 'survivor',
    [FeatGroup.planner]: 'planner', [FeatGroup.grinder]: 'grinder', [FeatGroup.merchant]: 'merchant', [FeatGroup.raider]: 'raider',
} as const;

const featKeys = {
    [FeatId.levels]: 'levels', [FeatId.profession]: 'profession', [FeatId.legacy]: 'legacy', [FeatId.zones]: 'zones',
    [FeatId.survivor]: 'survivor', [FeatId.planner]: 'planner', [FeatId.grinder]: 'grinder', [FeatId.strongSession]: 'strongSession',
    [FeatId.weekGold]: 'weekGold', [FeatId.sale]: 'sale', [FeatId.sellThrough]: 'sellThrough', [FeatId.raider]: 'raider',
    [FeatId.challenger]: 'challenger',
} as const;

const medalKeys = { [FeatMedal.bronze]: 'bronze', [FeatMedal.silver]: 'silver', [FeatMedal.gold]: 'gold' } as const;

const characterPath = (character?: string) => character ? `/characters/${character}` : '/characters';

type EvidenceRoute = (character?: string, week?: string, zone?: string) => { path: string; params?: Record<string, string> };

const evidenceRoutes: Record<FeatId, EvidenceRoute> = {
    [FeatId.levels]: (character?: string) => ({ path: '/progression', params: { tab: 'leveling', character: character ?? '' } }),
    [FeatId.profession]: (character?: string) => ({ path: characterPath(character) }),
    [FeatId.legacy]: (character?: string) => ({ path: '/progression', params: { tab: 'forever', character: character ?? '' } }),
    [FeatId.zones]: (character?: string) => ({ path: characterPath(character) }),
    [FeatId.survivor]: (character?: string) => ({ path: characterPath(character) }),
    [FeatId.planner]: () => ({ path: '/goals' }),
    [FeatId.grinder]: () => ({ path: '/farming' }),
    [FeatId.strongSession]: () => ({ path: '/farming' }),
    [FeatId.weekGold]: (_character?: string, week?: string, zone?: string) => ({
        path: '/recap', params: { reviewWeek: week ?? '', reviewZone: zone ?? '' },
    }),
    [FeatId.sale]: () => ({ path: '/ledger' }),
    [FeatId.sellThrough]: () => ({ path: '/market', params: { tab: 'sell' } }),
    [FeatId.raider]: (character?: string) => ({ path: characterPath(character) }),
    [FeatId.challenger]: () => ({ path: '/today' }),
};

const evidenceLink = (id: FeatId, tier: FeatTier, workspaceId: Guid, timeZoneId: string) => {
    const route = evidenceRoutes[id]?.(tier.characterId?.toString(), tier.weekStart ?? undefined, timeZoneId);
    if (!route) return undefined;
    return `${route.path}?${new URLSearchParams({ workspace: workspaceId.toString(), ...route.params })}`;
};

export const FeatsPanel = ({ workspaceId, timeZoneId, now, previousVisit }: {
    workspaceId: Guid; timeZoneId: string; now: Date; previousVisit?: Date;
}) => {
    const text = useTranslation(featsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const [result] = FeatsInWorkspace.use({ workspaceId, timeZoneId });
    const data = result.data;
    const groups = new Map<FeatGroup, AtlasFeat[]>();
    for (const feat of data?.entries ?? []) {
        const group = groups.get(feat.group) ?? [];
        group.push(feat);
        groups.set(feat.group, group);
    }
    const date = formatInZone(locale, timeZoneId, preferences.timeFormat);
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
    const percent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 2 });
    const value = (id: FeatId, amount: number) => {
        if (id === FeatId.sellThrough) return percent.format(amount / 100);
        if (id === FeatId.weekGold || id === FeatId.sale) return fillTemplate(text.gold, { value: number.format(amount) });
        if (id === FeatId.strongSession) return fillTemplate(text.multiplier, { value: number.format(amount) });
        return number.format(amount);
    };
    const isNew = previousVisit && containsVisitInstant(previousVisit, now);
    const newFeats = isNew ? (data?.entries ?? []).filter(feat => feat.tiers.some(tier => tier.earnedAt && isNew(tier.earnedAt))).length : 0;
    const streak = (weeks?: number | null) => weeks == null ? text.unknown : number.format(weeks);

    const renderFeat = (feat: AtlasFeat) => {
        const title = text.feats[featKeys[feat.id]];
        const next = feat.tiers.find(tier => !tier.earnedAt);
        return <li key={feat.id}>
            <strong>{title}</strong>
            {feat.progress == null ? <p className='recap-text recap-muted'>{text.unknown}</p> : <ul className='recap-rows'>
                {feat.tiers.map(tier => {
                    if (!tier.earnedAt) return null;
                    const link = evidenceLink(feat.id, tier, workspaceId, timeZoneId);
                    return <li key={tier.medal}>
                        {fillTemplate(text.earned, { medal: text.medals[medalKeys[tier.medal]], date: date(tier.earnedAt) })}
                        {link && <> · <AtlasLink to={link} aria-label={`${text.evidence}: ${title}`}>{text.evidence}</AtlasLink></>}{' · '}
                        <ShareCardButton key={workspaceId.toString()} workspaceId={workspaceId}
                            source={{ kind: 'feat', feat, tier, isDemo: data?.isDemo === true }} />
                    </li>;
                })}
                {next && <li>{fillTemplate(text.progress, {
                    medal: text.medals[medalKeys[next.medal]], value: value(feat.id, feat.progress), target: value(feat.id, next.target),
                })}</li>}
            </ul>}
        </li>;
    };

    return <Panel title={text.title}>
        <p className='recap-text'>{text.intro}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData}
            isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {data?.isDemo && <Tag severity='warn' value={text.demo} />}
            {newFeats > 0 && <Tag severity='info' value={fillTemplate(text.newFeats, { count: number.format(newFeats) })} />}
            <div>
                <h3 className='recap-heading'>{text.playWeeks}</h3>
                <p className='recap-text recap-muted'>{text.playHint}</p>
                <ul className='recap-rows'>
                    <li>{fillTemplate(text.current, { count: streak(data?.streak?.current) })}</li>
                    <li>{fillTemplate(text.best, { count: streak(data?.streak?.best) })}</li>
                </ul>
            </div>
            {[...groups].map(([group, entries]) => <div key={group}>
                <h3 className='recap-heading'>{text.groups[groupKeys[group]]}</h3>
                {group === FeatGroup.raider && <p className='recap-text recap-muted'>{text.draftReset}</p>}
                <ul className='recap-rows'>{entries.map(renderFeat)}</ul>
            </div>)}
        </QueryState>
    </Panel>;
};
