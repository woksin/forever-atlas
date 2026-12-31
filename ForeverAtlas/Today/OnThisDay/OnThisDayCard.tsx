import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { dateInZone } from '../../Agenda/Week/weekItems';
import { useNow } from '../../Agenda/useNow';
import { AtlasLink } from '../../Design/AtlasLink';
import { Panel } from '../../Design/Planning';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { FeatId } from '../../Recap/Feats/FeatId';
import { FeatMedal } from '../../Recap/Feats/FeatMedal';
import { featsText } from '../../Recap/Feats/featsText';
import { AnniversariesForWorkspace, type Anniversary, type OnThisDayFeat, type OnThisDayMoment } from './OnThisDay';
import { OnThisDayKind } from './OnThisDayKind';
import { onThisDayText } from './onThisDayText';

const useDailyDismissal = (workspaceId: Guid, today: string) => {
    const key = `forever-atlas:on-this-day:${workspaceId}`;
    const [dismissedOn, setDismissedOn] = useState(() => {
        try { return window.localStorage.getItem(key); } catch { return null; }
    });
    const dismiss = () => {
        setDismissedOn(today);
        try { window.localStorage.setItem(key, today); } catch { /* The current view still dismisses the card. */ }
    };
    return { visible: dismissedOn !== today, dismiss };
};

const medals = { [FeatMedal.bronze]: 'bronze', [FeatMedal.silver]: 'silver', [FeatMedal.gold]: 'gold' } as const;

const progressionTabs: Partial<Record<FeatId, string>> = { [FeatId.levels]: 'leveling', [FeatId.legacy]: 'forever' };

const featEvidence: Partial<Record<FeatId, string>> = {
    [FeatId.planner]: '/goals',
    [FeatId.grinder]: '/farming',
    [FeatId.strongSession]: '/farming',
    [FeatId.sale]: '/ledger',
    [FeatId.challenger]: '/recap/saga',
};

const featPath = (feat: OnThisDayFeat, timeZoneId: string, params: URLSearchParams) => {
    switch (feat.id) {
        case FeatId.weekGold:
            if (!feat.weekStart) return undefined;
            params.set('reviewWeek', feat.weekStart.toString());
            params.set('reviewZone', timeZoneId);
            return '/recap';
        case FeatId.sellThrough:
            params.set('tab', 'sell');
            return '/market';
        default: return featEvidence[feat.id];
    }
};

const evidenceLink = (moment: OnThisDayMoment, workspaceId: Guid, timeZoneId: string) => {
    const params = new URLSearchParams({ workspace: workspaceId.toString() });
    const character = moment.characterId?.toString();
    const journey = character ? `/characters/${character}` : '/recap/saga';
    const played = moment.fromPlayedTime || moment.kind === OnThisDayKind.personalBest;
    const tab = played ? 'leveling' : moment.feat && progressionTabs[moment.feat.id];
    const path = () => {
        if (tab) {
            params.set('tab', tab);
            if (character) params.set('character', character);
            return '/progression';
        }
        return moment.feat ? featPath(moment.feat, timeZoneId, params) ?? journey : journey;
    };
    return `${path()}?${params}`;
};

const momentLabels = {
    [OnThisDayKind.levelReached]: 'level',
    [OnThisDayKind.firstZoneVisit]: 'zone',
    [OnThisDayKind.bossKilled]: 'boss',
    [OnThisDayKind.personalBest]: 'best',
} as const;

const useMemoryLabel = (moment: OnThisDayMoment) => {
    const text = useTranslation(onThisDayText);
    const featText = useTranslation(featsText);
    const { fill } = useMessageFormat();
    if (moment.feat) {
        const name = FeatId[moment.feat.id] as keyof typeof featText.feats;
        return fill(text.feat, { medal: featText.medals[medals[moment.feat.medal]], feat: featText.feats[name] });
    }
    const label = momentLabels[moment.kind as keyof typeof momentLabels];
    return label ? fill(text[label], {
        character: moment.characterName?.toString() ?? '', subject: moment.subject ?? '', level: moment.level ?? '',
    }) : null;
};

const Memory = ({ entry, workspaceId, timeZoneId }: { entry: Anniversary; workspaceId: Guid; timeZoneId: string }) => {
    const text = useTranslation(onThisDayText);
    const { fill, locale } = useMessageFormat();
    const { moment, months } = entry;
    const summary = useMemoryLabel(moment);
    if (!summary) return null;
    const age = months === 1 ? text.month : months < 12 ? fill(text.months, { count: months }) :
        months === 12 ? text.year : fill(text.years, { count: months / 12 });
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: timeZoneId }).format(new Date(moment.at));
    return <li><AtlasLink to={evidenceLink(moment, workspaceId, timeZoneId)}>{summary}</AtlasLink> · {age} · {date}</li>;
};

const TodayMemories = ({ workspaceId, timeZoneId, dismiss }: { workspaceId: Guid; timeZoneId: string; dismiss: () => void }) => {
    const text = useTranslation(onThisDayText);
    const [result] = AnniversariesForWorkspace.use({ workspaceId, timeZoneId });
    const data = result.isSuccess ? result.data : undefined;
    if (!data?.entries?.length) return null;

    return <Panel title={text.title} aside={<Button label={text.dismiss} variant='ghost' size='small' onClick={dismiss} />}>
        {data.isDemo && <div><Tag severity='warn' value={text.demo} /></div>}
        <ul>
            {data.entries.map(entry => <Memory key={entry.moment.key} entry={entry} workspaceId={workspaceId} timeZoneId={timeZoneId} />)}
        </ul>
        <p className='atlas-text-secondary'>{text.retained}</p>
    </Panel>;
};

export const OnThisDayCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const [timeZoneId] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone);
    const today = dateInZone(useNow(), timeZoneId);
    const { visible, dismiss } = useDailyDismissal(workspaceId, today);
    return visible ? <TodayMemories key={today} workspaceId={workspaceId} timeZoneId={timeZoneId} dismiss={dismiss} /> : null;
};
