// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { AtlasLink } from '../../Design/AtlasLink';
import { formatRange } from '../../Design/evidence';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { ShareCardButton } from '../../Exporting/Cards/ShareCardDialog';
import type { CardBest, ShareCardRosterEntry } from '../../Exporting/Cards/cardFields';
import { formatSignedCopper } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { containsVisitInstant, formatInZone, isoWeekEnd } from '../recapPeriod';
import { PersonalBestsInWorkspace } from './PersonalBests';
import { personalBestsText } from './personalBestsText';

interface RecordRow {
    id: string;
    at: Date;
    value: string;
    source: string;
    to: string;
    best: CardBest;
}

const RecordGroup = ({ title, records, date, isNew, workspaceId, roster, isDemo }: {
    title: string; records: RecordRow[]; date: (at: Date) => string; isNew?: (at: Date) => boolean;
    workspaceId: Guid; roster?: readonly ShareCardRosterEntry[]; isDemo: boolean;
}) => {
    const text = useTranslation(personalBestsText);
    return <div>
        <h3 className='recap-heading'>{title}</h3>
        {records.length === 0 ? <p className='recap-text recap-muted'>{text.empty}</p> : <ul className='recap-rows'>
            {records.map(row => <li key={row.id}>
                <strong>{row.value}</strong>{' · '}{date(row.at)}{' · '}
                <AtlasLink to={row.to}>{row.source}</AtlasLink>
                {isNew?.(row.at) && <> <Tag severity='info' value={text.newRecord} /></>}{' · '}
                <ShareCardButton key={workspaceId.toString()} workspaceId={workspaceId} roster={roster}
                    source={{ kind: 'best', best: row.best, isDemo }} />
            </li>)}
        </ul>}
    </div>;
};

export const PersonalBestsPanel = ({ workspaceId, timeZoneId, previousVisit, now, names, roster }: {
    workspaceId: Guid; timeZoneId: string; previousVisit?: Date; now: Date; names: ReadonlyMap<string, string>;
    roster?: readonly ShareCardRosterEntry[];
}) => {
    const text = useTranslation(personalBestsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const [result] = PersonalBestsInWorkspace.use({ workspaceId, timeZoneId });
    const { farmRates = [], sales = [], levels = [], weeks = [], isDemo } = result.data ?? {};
    const date = formatInZone(locale, timeZoneId, preferences.timeFormat);
    const gold = (value: number) => formatSignedCopper(value, false, locale);
    const link = (path: string, params?: Record<string, string>, hash = '') =>
        `${path}?${new URLSearchParams({ workspace: workspaceId.toString(), ...params })}${hash}`;
    const isNew = previousVisit && containsVisitInstant(previousVisit, now);

    const group = (title: string, records: RecordRow[]) => <RecordGroup title={title} records={records} date={date} isNew={isNew}
        workspaceId={workspaceId} roster={roster} isDemo={isDemo === true} />;

    return <Panel title={text.title}>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData}
            isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {isDemo && <Tag severity='warn' value={text.demo} />}
            {group(text.farm, farmRates.map(row => ({
                id: row.sessionId.toString(), at: row.at, value: fillTemplate(text.rate, { gold: gold(row.copperPerHour) }),
                source: row.routeName ?? text.farmSource, to: link('/farming', undefined, '#sessions-title'), best: { type: 'farm', row },
            })))}
            {group(text.sale, sales.map(row => ({
                id: row.ledgerKey, at: row.at, value: gold(row.copper),
                source: row.description ?? text.saleSource, to: link('/ledger', undefined, '#ledger-lines-title'), best: { type: 'sale', row },
            })))}
            {group(text.level, levels.map(row => {
                const character = names.get(row.characterId.toString());
                return {
                    id: `${row.characterId}/${row.level}`, at: row.at,
                    value: fillTemplate(text.duration, {
                        hours: Math.floor(row.playedSeconds / 3600), minutes: Math.floor(row.playedSeconds % 3600 / 60), seconds: row.playedSeconds % 60,
                    }),
                    source: character ? fillTemplate(text.namedLevel, { character, level: row.level }) : fillTemplate(text.levelSource, { level: row.level }),
                    to: link('/progression', { tab: 'leveling', character: row.characterId.toString() }), best: { type: 'level', row },
                };
            }))}
            {group(text.week, weeks.map(row => ({
                id: row.weekStart, at: row.at, value: gold(row.netCopper),
                source: formatRange(row.weekStart, isoWeekEnd(row.weekStart), locale),
                to: link('/recap', { reviewWeek: row.weekStart, reviewZone: timeZoneId }), best: { type: 'week', row },
            })))}
        </QueryState>
    </Panel>;
};
