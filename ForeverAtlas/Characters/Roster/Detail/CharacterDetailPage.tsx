// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink, useParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, Paper, Typography } from '@mui/material';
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
import { CurrencyBalancesPanel } from '../Currencies/CurrencyBalancesPanel';
import { SectionSourcesPanel } from '../Sources/SectionSourcesPanel';
import { JourneyPanel } from '../../Journey/Timeline/JourneyPanel';
import { HearthPanel } from '../../Travel/Hearth/HearthReading';
import { PreparationCard } from '../../Preparation/PreparationCard';
import { PinnedJournalNote } from '../../Journal/Listing/PinnedJournalNote';
import { CharacterHubSections } from '../../Hub/CharacterHubSections';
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
        <Paper variant='outlined' sx={{ p: { xs: 1.5, sm: 2 }, flex: { xs: '1 1 100%', sm: '1 1 260px' } }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                <Typography variant='h6' component='h2'>{title}</Typography>
                <Box sx={{ display: 'flex', gap: 0.5 }}>
                    {!unknown && age.stale && <Chip size='small' color='warning' label={text.stale} />}
                    <CompletenessChip completeness={completeness} />
                </Box>
            </Box>
            <Typography variant='body2' color='text.secondary'>{[evidence, ...evidenceAgeMarkers(age, format.locale)].join(' · ')}</Typography>
            {detail && <Typography variant='body2' sx={{ mt: 0.5 }}>{detail}</Typography>}
            {unknown && <Typography variant='body2' color='text.secondary' sx={{ mt: 1 }}>{howToRefresh}</Typography>}
        </Paper>
    );
};

export const CharacterDetailPage = () => {
    const { detail: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const { id } = useParams();
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id;
    const [result, reload] = CharacterById.when(!!workspaceId && !!id).use(workspaceId && id ? { workspaceId, id: Guid.parse(id) } : undefined);
    const c = result.data?.workspaceId?.toString() === workspaceId?.toString() ? result.data : undefined;
    const professionSection = c?.professionSkillLines ?? c?.professions;
    const professionCount = c?.professionSkillLines?.lines.length ?? c?.professions?.skills.length;
    const stacks = (count: number, source?: string | null) => {
        const detail = format.fill(text.bagsDetail, { count });
        return source ? format.fill(text.withSource, { detail, source }) : detail;
    };

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Button component={RouterLink} to='/characters' sx={{ alignSelf: 'flex-start' }}>{text.back}</Button>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!c || !c.name} emptyMessage={text.notFound}>
                {c && (
                    <>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                            <Typography variant='h1' component='h1' sx={{ overflowWrap: 'anywhere' }}>{c.name}</Typography>
                            {c.isDemo && <Chip size='small' color='warning' label={text.demoData} />}
                            {workspaceId && !c.retiredAt && <SlotPressureBadge key={`${workspaceId}:${c.id}`} workspaceId={workspaceId} characterId={c.id} />}
                        </Box>
                        <Typography color='text.secondary'>
                            {format.fill(text.summary, {
                                identity: [c.level != null ? format.fill(text.level, { level: c.level }) : text.levelUnknown, c.race, c.class, c.faction].filter(Boolean).join(' · '),
                                region: c.region, ruleset: c.ruleset, time: formatRelative(c.lastObservedAt, undefined, format.locale),
                            })}
                        </Typography>
                        {c.conflictingRuleset && <Alert severity='warning'>
                            {format.fill(text.rulesetConflict, { observed: c.conflictingRuleset, ruleset: c.ruleset })}
                        </Alert>}
                        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                            {[['gear', text.tabGear], ['leveling', text.tabLeveling], ['quests', text.tabQuests], ['reputation', text.tabReputation], ['training', text.tabTraining]].map(([tab, label]) => (
                                <Button key={tab} size='small' variant='outlined' component={RouterLink} to={`/progression?tab=${tab}&character=${c.id}`}>{label}</Button>
                            ))}
                        </Box>
                        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
                            <SectionCard title={text.bags} completeness={c.bags?.completeness} observedAt={c.bags?.observedAt} detail={c.bags?.items ? stacks(c.bags.items.length, c.bags.source) : undefined} howToRefresh={text.bagsRefresh} />
                            <SectionCard title={text.bank} completeness={c.bank?.completeness} observedAt={c.bank?.observedAt} detail={c.bank?.items ? stacks(c.bank.items.length, c.bank.source) : undefined} howToRefresh={text.bankRefresh} />
                            <SectionCard title={text.equipment} completeness={c.equipment?.completeness} observedAt={c.equipment?.observedAt} detail={c.equipment ? format.fill(text.equipmentDetail, { count: c.equipment.slots.length }) : undefined} howToRefresh={text.equipmentRefresh} />
                            <SectionCard title={text.professions} completeness={professionSection?.completeness} observedAt={professionSection?.observedAt} detail={professionCount == null ? undefined : format.fill(text.professionsDetail, { count: professionCount })} howToRefresh={text.professionsRefresh} />
                            <SectionCard title={text.currency} completeness={c.currency?.completeness} observedAt={c.currency?.observedAt} detail={c.currency?.copper != null ? formatCopper(c.currency.copper, format.locale) : undefined} howToRefresh={text.currencyRefresh} />
                        </Box>
                        <Box><Button size='small' component={RouterLink} to='/settings/coverage'>{text.coverage}</Button></Box>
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
                        <CharacterHubSections characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} characterName={c.name.toString()} />
                        {!c.retiredAt && <TalentPlansPanel key={`${c.workspaceId}:${c.id}`} characterId={c.id} workspaceId={c.workspaceId} level={c.level} />}
                        <HearthPanel characterId={c.id} workspaceId={c.workspaceId} />
                        <ForeverProgressionPanel characterId={c.id} />
                        <JourneyPanel characterId={c.id.toString()} workspaceId={c.workspaceId.toString()} isDemo={c.isDemo} identity={c} />
                    </>
                )}
            </QueryState>
        </Box>
    );
};
