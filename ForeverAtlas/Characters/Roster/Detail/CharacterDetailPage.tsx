// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { GoldHistoryPanel } from '../../../Ledger/GoldHistory/GoldHistoryPanel';
import { GuildPointsPanel } from '../../../Agenda/GuildPoints/GuildPointsPanel';
import { RaidAttendancePanel } from '../../../Agenda/Lockouts/Attendance/RaidAttendancePanel';
import { BossAttemptsPanel } from '../../../Agenda/Lockouts/BossAttempts/BossAttemptsPanel';
import { PerformancePanel } from '../../Performance/Reading/PerformancePanel';
import { MailboxGoldPanel } from '../../../Agenda/Mailbox/Waiting/MailboxGoldPanel';
import { ForeverProgressionPanel } from '../../../Progression/ForeverMechanics/Observing/ForeverProgressionPanel';
import { ProfessionSkillLinesPanel } from '../../../Professions/Matrix/SkillLines/ProfessionSkillLinesPanel';
import { CharacterById } from './Detail';
import { CharacterShareCard } from './CharacterShareCard';
import { CurrencyBalancesPanel } from '../Currencies/CurrencyBalancesPanel';
import { SectionSourcesPanel } from '../Sources/SectionSourcesPanel';
import { JourneyPanel } from '../../Journey/Timeline/JourneyPanel';
import { HearthPanel } from '../../Travel/Hearth/HearthReading';
import { PreparationCard } from '../../Preparation/PreparationCard';
import { PinnedJournalNote } from '../../Journal/Listing/PinnedJournalNote';
import { CharacterHubSections } from '../../Hub/CharacterHubSections';
import { SendToGamePanel } from '../../SendToGame/SendToGamePanel';
import { TalentPlansPanel } from '../../Talents/Plans/TalentPlansPanel';
import { assessEvidenceAge, evidenceAgeMarkers } from '../../../Design/evidence';
import { WeaponSkillsPanel } from '../../WeaponSkills/Tracking/WeaponSkillsPanel';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { SlotPressureBadge } from '../../../Inventory/Storage/Planning/SlotPressureBadge';
import { LootAddonPanel } from '../../../Accounts/Import/LootAddons/Reading/LootAddonPanel';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import './detail.css';

interface SectionCardProps {
    title: string;
    completeness?: SectionCompleteness;
    observedAt?: Date;
    detail?: ReactNode;
    howToRefresh: string;
}

const SectionCard = ({ title, completeness, observedAt, detail, howToRefresh }: SectionCardProps) => {
    const { detail: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const unknown = completeness === undefined || completeness === SectionCompleteness.unknown;
    const age = assessEvidenceAge(observedAt, 'characterSection', useEvidenceAgeLimits());
    const evidence = format.fill(text.observed, { time: observedAt ? formatRelative(observedAt, undefined, format.locale) : text.never });
    return (
        <Surface className='section-card'>
            <div className='section-card__header'>
                <h2 className='section-card__title'>{title}</h2>
                <div className='section-card__tags'>
                    {!unknown && age.stale && <Tag severity='warn' value={text.stale} />}
                    <CompletenessChip completeness={completeness} />
                </div>
            </div>
            <p className='section-card__text section-card__text--secondary'>{[evidence, ...evidenceAgeMarkers(age, format.locale)].join(' · ')}</p>
            {detail && <p className='section-card__text section-card__detail'>{detail}</p>}
            {unknown && <p className='section-card__text section-card__text--secondary section-card__refresh'>{howToRefresh}</p>}
        </Surface>
    );
};

export const CharacterDetailPage = () => {
    const { detail: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const { id } = useParams();
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id;
    const [result, reload] = CharacterById.when(!!workspaceId && !!id).use(workspaceId && id ? { workspaceId, id: Guid.parse(id) } : undefined);
    // Before the workspace is known, the empty placeholder must not count as a character.
    const c = workspaceId && result.data?.id && result.data.workspaceId?.toString() === workspaceId.toString() ? result.data : undefined;
    const professionSection = c?.professionSkillLines ?? c?.professions;
    const professionCount = c?.professionSkillLines?.lines.length ?? c?.professions?.skills.length;
    const stacks = (count: number, source?: string | null) => {
        const detail = format.fill(text.bagsDetail, { count });
        return source ? format.fill(text.withSource, { detail, source }) : detail;
    };

    return (
        <section className='character-detail'>
            <AtlasLinkButton to='/characters' variant='ghost' style={{ alignSelf: 'flex-start' }}>{text.back}</AtlasLinkButton>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!c || !c.name} emptyMessage={text.notFound}>
                {c && (
                    <>
                        <div className='character-detail__heading'>
                            <h1 className='character-detail__title'>{c.name}</h1>
                            {c.isDemo && <Tag severity='warn' value={text.demoData} />}
                            <CharacterShareCard key={`${c.workspaceId}:${c.id}`} workspaceId={c.workspaceId} character={c} />
                            {workspaceId && !c.retiredAt && <SlotPressureBadge key={`${workspaceId}:${c.id}`} workspaceId={workspaceId} characterId={c.id} />}
                        </div>
                        <p className='character-detail__summary'>
                            {format.fill(text.summary, {
                                identity: [c.level != null ? format.fill(text.level, { level: c.level }) : text.levelUnknown, c.race, c.class, c.faction].filter(Boolean).join(' · '),
                                region: c.region, ruleset: c.ruleset, time: formatRelative(c.lastObservedAt, undefined, format.locale),
                            })}
                        </p>
                        {c.conflictingRuleset && <div role='alert'>
                            <Message severity='warn' text={format.fill(text.rulesetConflict, { observed: c.conflictingRuleset, ruleset: c.ruleset })} live={false} />
                        </div>}
                        <div className='character-detail__row'>
                            {[['gear', text.tabGear], ['leveling', text.tabLeveling], ['quests', text.tabQuests], ['reputation', text.tabReputation], ['training', text.tabTraining]].map(([tab, label]) => (
                                <AtlasLinkButton key={tab} size='small' variant='outline' to={`/progression?tab=${tab}&character=${c.id}`}>{label}</AtlasLinkButton>
                            ))}
                        </div>
                        <div className='character-detail__cards'>
                            <SectionCard title={text.bags} completeness={c.bags?.completeness} observedAt={c.bags?.observedAt} detail={c.bags?.items ? stacks(c.bags.items.length, c.bags.source) : undefined} howToRefresh={text.bagsRefresh} />
                            <SectionCard title={text.bank} completeness={c.bank?.completeness} observedAt={c.bank?.observedAt} detail={c.bank?.items ? stacks(c.bank.items.length, c.bank.source) : undefined} howToRefresh={text.bankRefresh} />
                            <SectionCard title={text.equipment} completeness={c.equipment?.completeness} observedAt={c.equipment?.observedAt} detail={c.equipment ? format.fill(text.equipmentDetail, { count: c.equipment.slots.length }) : undefined} howToRefresh={text.equipmentRefresh} />
                            <SectionCard title={text.professions} completeness={professionSection?.completeness} observedAt={professionSection?.observedAt} detail={professionCount == null ? undefined : format.fill(text.professionsDetail, { count: professionCount })} howToRefresh={text.professionsRefresh} />
                            <SectionCard title={text.currency} completeness={c.currency?.completeness} observedAt={c.currency?.observedAt} detail={c.currency?.copper != null ? formatCopper(c.currency.copper, format.locale) : undefined} howToRefresh={text.currencyRefresh} />
                        </div>
                        <div><AtlasLinkButton size='small' to='/settings/coverage'>{text.coverage}</AtlasLinkButton></div>
                        <ProfessionSkillLinesPanel workspaceId={c.workspaceId} characterId={c.id} />
                        <WeaponSkillsPanel key={`skills-${c.id}`} workspaceId={c.workspaceId} characterId={c.id} isDemo={c.isDemo} canEdit={!c.retiredAt} />
                        {!c.isDemo && <GuildPointsPanel key={`guild-${c.id}`} workspaceId={c.workspaceId} characterId={c.id} canRecord={!c.retiredAt} />}
                        <SectionSourcesPanel characterId={c.id} onChanged={() => reload({ workspaceId: c.workspaceId, id: c.id })} />
                        <CurrencyBalancesPanel workspaceId={c.workspaceId} characterId={c.id} />
                        <GoldHistoryPanel workspaceId={c.workspaceId.toString()} characterId={c.id.toString()} />
                        {!c.isDemo && <LootAddonPanel workspaceId={c.workspaceId} characterId={c.id} />}
                        <MailboxGoldPanel workspaceId={c.workspaceId} characterId={c.id} />
                        <RaidAttendancePanel key={c.id.toString()} workspaceId={c.workspaceId} characterId={c.id} />
                        {!c.isDemo && <BossAttemptsPanel key={`boss-attempts-${c.id}`} workspaceId={c.workspaceId} characterId={c.id.toString()} />}
                        {!c.isDemo && <PerformancePanel key={`performance-${c.id}`} workspaceId={c.workspaceId} characterId={c.id} />}
                        {workspaceId && c.name && c.id?.toString() === id && !c.isDemo && <PreparationCard key={`${workspaceId}:${c.id}`} workspaceId={workspaceId} characterId={c.id} characterName={c.name.toString()} />}
                        <PinnedJournalNote key={`journal-${c.id}`} workspaceId={c.workspaceId} characterId={c.id.toString()} />
                        {!c.isDemo && !c.retiredAt && <SendToGamePanel key={`send-${c.id}`} workspaceId={c.workspaceId} characterId={c.id.toString()} name={c.name.toString()} />}
                        <CharacterHubSections characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} characterName={c.name.toString()} />
                        {!c.retiredAt && <TalentPlansPanel key={`${c.workspaceId}:${c.id}`} characterId={c.id} workspaceId={c.workspaceId} level={c.level} />}
                        <HearthPanel characterId={c.id} workspaceId={c.workspaceId} />
                        <ForeverProgressionPanel characterId={c.id} />
                        <JourneyPanel characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} isDemo={c.isDemo} identity={c} />
                    </>
                )}
            </QueryState>
        </section>
    );
};
