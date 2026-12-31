// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { WelcomeBack } from '../WelcomeBack/WelcomeBack';
import { ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { SummaryForWorkspace } from './Overview';
import { PrepWindowsTodayCard } from '../../Agenda/EventPrep/PrepWindowsPanel';
import { RepeatablesTodaySignal } from '../../Agenda/Repeatables/Listing/RepeatablesTodaySignal';
import { CompanionStripLink } from '../../Companion/CompanionStripLink';
import { TodayAdvisor } from '../Advice/Current/TodayAdvisor';
import { HtmlSnapshotDownload } from '../Export/HtmlSnapshot/HtmlSnapshotDownload';
import { SinceLastVisitCard } from '../SinceLastVisit/SinceLastVisitCard';
import { groupRunPrepText } from '../../Progression/RaidPrep/GroupRun/groupRunPrepText';
import { RaidPrepTodaySignal } from '../../Progression/RaidPrep/Summary/RaidPrepTodaySignal';
import { DropAttemptsTodaySignal } from '../../Farming/DropAttempts/Tracking/DropAttemptsTodaySignal';
import { RestockTodaySignal } from '../../Inventory/Restock/Shortfall/RestockTodaySignal';
import { GoalTreeTodaySignal } from '../../Goals/Tree/GoalTreeTodaySignal';
import { MailRoutingTodaySignal } from '../../Inventory/MailRouting/WaitingPlans/MailRoutingTodaySignal';
import { StorageTodaySignal } from '../../Inventory/Storage/TodaySignal/StorageTodaySignal';
import { ProfessionSkillLinesPanel } from '../../Professions/Matrix/SkillLines/ProfessionSkillLinesPanel';
import { IdleCooldownTodayHint } from '../../Professions/Cooldowns/Idle/IdleCooldownTodayHint';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { QueryState } from '../../Design/QueryState';
import { EmptyState as SharedEmptyState } from '../../Design/EmptyState';
import { formatCopper } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ChallengesCard } from '../Challenges/ChallengesCard';
import { TimeCapsuleOpeningCard } from '../TimeCapsules/TimeCapsuleOpeningCard';
import { OnThisDayCard } from '../OnThisDay/OnThisDayCard';
import { todayText } from '../todayText';
import { layoutText } from '../../Layout/layoutText';
import './TodayPage.css';

const MetricCard = ({ label, value, subtitle }: { label: string; value: ReactNode; subtitle: string }) => (
    <Surface className='today-page__metric'>
        <span className='today-page__metric-label'>{label}</span>
        <div className='today-page__metric-value'>{value}</div>
        <p className='today-page__muted'>{subtitle}</p>
    </Surface>
);

const EmptyState = () => {
    const { page } = useTranslation(todayText);
    return (
        <SharedEmptyState
            reason='noImport'
            section='today'
            message={page.emptyMessage}
            action={{ label: page.importExport, to: '/welcome' }}
            secondary={<AtlasLinkButton variant='outline' to='/welcome?source=demo'>{page.loadDemo}</AtlasLinkButton>} />
    );
};

export const TodayPage = () => {
    const { page, overview } = useTranslation(todayText);
    const { title: groupRunPrep } = useTranslation(groupRunPrepText);
    const { nav } = useTranslation(layoutText);
    const format = useMessageFormat();
    const [showsAllNotices, setShowsAllNotices] = useState(false);
    const { selected, isLoading } = useSelectedWorkspace();
    const [summary] = SummaryForWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const data = summary.data;

    // Everything under the headline answer. It is passed into the advisor so the headline renders first without a second advice query.
    const content = (
        <>
            {selected && !selected.isDemo && <WelcomeBack key={`return:${selected.id}`} workspaceId={selected.id} />}
            {selected && <>
                <SinceLastVisitCard workspaceId={selected.id} />
                <OnThisDayCard key={`on-this-day:${selected.id}`} workspaceId={selected.id} />
            </>}
            {selected && !selected.isDemo && <TimeCapsuleOpeningCard key={`capsules:${selected.id}`} workspaceId={selected.id} />}
            {selected && !selected.isDemo && <ChallengesCard key={`challenges:${selected.id}`} workspaceId={selected.id} />}
            {!selected ? (isLoading ? <p role='status' className='today-page__muted'>{page.loading}</p> : <EmptyState />) : (
                <QueryState isReady={summary.isReady} isPerforming={summary.isPerforming} hasData={summary.hasData} isAuthorized={summary.isAuthorized} isSuccess={summary.isSuccess} isEmpty={!data || data.characterCount === 0} emptyMessage={<EmptyState />}>
                    {data && (
                        <>
                            <div className='today-page__metrics'>
                                <MetricCard
                                    label={overview.liquidGold}
                                    value={data.observedLiquidCopper == null ? overview.unknown : formatCopper(data.observedLiquidCopper, format.locale)}
                                    subtitle={data.observedLiquidCopper == null ? overview.liquidUnknown : format.fill(overview.liquidSubtitle, { characters: data.characterCount, stale: data.staleCount })}
                                />
                                <MetricCard label={overview.characters} value={format.number(data.characterCount)} subtitle={overview.charactersSubtitle} />
                                <MetricCard label={overview.stale} value={format.number(data.staleCount)} subtitle={overview.staleSubtitle} />
                                <MetricCard label={overview.unknownBanks} value={format.number(data.charactersWithUnknownBank)} subtitle={overview.unknownBanksSubtitle} />
                            </div>
                            <AtlasLinkButton size='small' variant='ghost' to={`/raid-prep?workspace=${selected.id.toString()}`} className='today-page__link'>{groupRunPrep}</AtlasLinkButton>
                            <div role='status' className='today-page__notice'>
                                <Message severity='info' text={page.coverageNotice} live={false} />
                                <AtlasLinkButton size='small' variant='ghost' to='/settings/coverage'>{page.coverageAction}</AtlasLinkButton>
                            </div>
                        </>
                    )}
                </QueryState>
            )}
            {selected && !selected.isDemo && <PrepWindowsTodayCard key={String(selected.id)} workspaceId={selected.id} />}
            {/* TodayPage.css shows the first two and every warning until the player asks for the rest. */}
            <div className='today-page__notices'>
                <div className={showsAllNotices ? 'today-page__signals' : 'today-page__signals today-page__signals--first'}>
                    {selected && !selected.isDemo && <RepeatablesTodaySignal key={`repeatables:${selected.id}`} workspaceId={selected.id} />}
                    {selected && <RaidPrepTodaySignal key={selected.id.toString()} workspaceId={selected.id} />}
                    {selected && <DropAttemptsTodaySignal key={`drops:${selected.id.toString()}`} workspaceId={selected.id} />}
                    {selected && <RestockTodaySignal key={`restock:${selected.id.toString()}`} workspaceId={selected.id} />}
                    {selected && <MailRoutingTodaySignal key={`mail-routing:${selected.id.toString()}`} workspaceId={selected.id} />}
                    {selected && <StorageTodaySignal key={`storage:${selected.id.toString()}`} workspaceId={selected.id} />}
                    {selected && <GoalTreeTodaySignal key={`goals:${selected.id.toString()}`} workspaceId={selected.id} />}
                    {selected && !selected.isDemo && <IdleCooldownTodayHint key={String(selected.id)} workspaceId={selected.id} />}
                </div>
                <Button size='small' variant='outline' className='today-page__notices-toggle' aria-expanded={showsAllNotices}
                    label={showsAllNotices ? page.showFewerNotices : page.showAllNotices} onClick={() => setShowsAllNotices(!showsAllNotices)} />
            </div>
            {selected && <ProfessionSkillLinesPanel key={`professions:${selected.id}`} workspaceId={selected.id} />}
            {selected && <AtlasLinkButton size='small' variant='ghost' to={`/alerts?workspace=${selected.id.toString()}`} className='today-page__link'>{nav.alerts}</AtlasLinkButton>}
        </>
    );

    return (
        <section className='today-page'>
            <h1 className='today-page__title'>{page.title}</h1>
            {selected ? <TodayAdvisor workspaceId={selected.id}>{content}</TodayAdvisor> : content}
            {selected && <div className='today-page__actions'>
                <CompanionStripLink workspaceId={selected.id.toString()} />
                <HtmlSnapshotDownload key={selected.id.toString()} workspaceId={selected.id} />
            </div>}
        </section>
    );
};
