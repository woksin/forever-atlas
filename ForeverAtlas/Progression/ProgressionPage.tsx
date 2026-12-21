// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { EmptyState } from '../Design/EmptyState';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Tabs } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SightingsPanel } from './Sightings/Observing/SightingsPanel';
import { HunterPetsPanel } from '../Characters/Pets/Roster/HunterPetsPanel';
import { TalentBuildPanel } from '../Characters/Talents/Compare/TalentBuildPanel';
import { InstanceRecapPanel } from './Instances/Recaps/InstanceRecapPanel';
import { RaidNightCostPanel } from './Instances/RaidNightCost/RaidNightCostPanel';
import { DungeonSplitsPanel } from './Instances/Splits/DungeonSplitsPanel';
import { dungeonSplitsText } from './Instances/Splits/dungeonSplitsText';
import { HubOverview } from './Hub/Overview/HubOverview';
import { ForeverProgressionPanel } from './ForeverMechanics/Observing/ForeverProgressionPanel';
import { GearTab } from './Gear/GearTab';
import { LootProfilePanel } from '../Groups/LootProfile/LootProfilePanel';
import { SimulatorExportPanel } from './Gear/SimulatorExport/SimulatorExportPanel';
import { ItemSetProgressPanel } from './Gear/ItemSets/Listing/ItemSetProgressPanel';
import { GearSetsPanel } from './Gear/GearSets/Listing/GearSetsPanel';
import { GearTargetBoard } from './Gear/Targets/ReadingBoard/GearTargetBoard';
import { UpgradeAdvisorTab } from './Gear/UpgradeAdvisor/Comparing/UpgradeAdvisorTab';
import { LevelingEtaPanel } from './Leveling/Eta/LevelingEtaPanel';
import { LevelingInvestmentPanel } from './Leveling/Investment/LevelingInvestmentPanel';
import { LevelingTab } from './Leveling/LevelingTab';
import { PlayedTimePanel } from './Leveling/PlayedTime/PlayedTimePanel';
import { LevelingQueuePanel } from './Leveling/Queue/LevelingQueuePanel';
import { RestedXpPanel } from './Leveling/RestedXp/RestedXpPanel';
import { LevelingTargetEditor } from './Leveling/Targets';
import { QuestsTab } from './Quests/QuestsTab';
import { QuestRewardPanel } from './Quests/RewardChoices/QuestRewardPanel';
import { QuestItemNeedPanel } from './Quests/ItemNeeds/QuestItemNeedPanel';
import { WatchedQuestsPanel } from './Quests/Watching/WatchedQuestsPanel';
import { AltQuestOverlapPanel } from './Quests/Overlap/AltQuestOverlapPanel';
import { QuestTriagePanel } from './Quests/Triage/QuestTriagePanel';
import { ReputationTab } from './Reputation/ReputationTab';
import { RaidsTab } from './Raids/RaidsTab';
import { TrainingAssistantPanel } from './Training/Assistant/TrainingAssistantPanel';
import { TrainingTab } from './Training/Needs/TrainingTab';
import { TrainingVisitsPanel } from './Training/Visits/TrainingVisitsPanel';
import { PvpProgressPanel } from './Pvp/Overview/PvpProgressPanel';
import { progressionText } from './progressionText';
import './ProgressionPage.css';

const tabs = [
    { key: 'hub', perCharacter: false },
    { key: 'gear', perCharacter: true },
    { key: 'itemSets', perCharacter: false },
    { key: 'upgrades', perCharacter: true },
    { key: 'leveling', perCharacter: true },
    { key: 'quests', perCharacter: true },
    { key: 'questOverlap', perCharacter: false },
    { key: 'reputation', perCharacter: true },
    { key: 'raids', perCharacter: false },
    { key: 'sightings', perCharacter: false },
    { key: 'hunterPets', perCharacter: false },
    { key: 'talentBuilds', perCharacter: false },
    { key: 'recaps', perCharacter: false },
    { key: 'training', perCharacter: true },
    { key: 'forever', perCharacter: true },
    { key: 'pvp', perCharacter: false },
] as const;

/** Progression: hub overview plus per-character gear, leveling, quests, reputation training and Forever observations, and workspace raid plans. */
export const ProgressionPage = () => {
    const { page } = useTranslation(progressionText);
    const characterId = useId();
    const { selected } = useSelectedWorkspace();
    const [params, setParams] = useSearchParams();
    const [directory] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const characters = [...directory.data].sort((a, b) => String(a.name).localeCompare(String(b.name)));
    const tab = tabs.find(candidate => candidate.key === params.get('tab')) ?? tabs[0];
    const character = characters.find(candidate => candidate.id.toString() === params.get('character')) ?? characters[0];

    const open = (nextTab: string, characterId?: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        next.set('tab', nextTab);
        if (characterId) next.set('character', characterId);
        return next;
    });

    const content = <>
            {!selected && <EmptyState reason='noImport' section='progression' message={page.selectWorkspace} />}
            {selected && tab.key === 'hub' && <HubOverview workspaceId={selected.id} onOpen={open} />}
            {selected && tab.key === 'itemSets' && <ItemSetProgressPanel key={selected.id.toString()} workspaceId={selected.id} />}
            {selected && tab.key === 'sightings' && <SightingsPanel workspaceId={selected.id} />}
            {selected && tab.key === 'hunterPets' && <HunterPetsPanel workspaceId={selected.id} />}
            {selected && tab.key === 'talentBuilds' && <TalentBuildPanel workspaceId={selected.id} />}
            {selected && tab.key === 'recaps' && <InstanceRunViews workspaceId={selected.id} isDemo={selected.isDemo} />}
            {selected && tab.key === 'raids' && (
                <RaidsTab workspaceId={selected.id} isDemo={selected.isDemo} characters={characters.map(c => ({ id: c.id, name: String(c.name), isDemo: c.isDemo }))} />
            )}
            {selected && tab.perCharacter && !character && (
                <EmptyState reason='noImport' section='progression' message={page.noCharacters} />
            )}
            {selected && character && tab.key === 'gear' && <>
                <LootProfilePanel workspace={selected} character={character} />
                <GearTab key={character.id.toString()} characterId={character.id} workspaceId={selected.id} />
            </>}
            {selected && character && character.retiredAt == null && tab.key === 'gear' && <GearTargetBoard key={`targets-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />}
            {selected && character && tab.key === 'gear' && <SimulatorExportPanel key={`sim-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />}
            {selected && character && tab.key === 'gear' && <GearSetsPanel key={`sets-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />}
            {selected && tab.key === 'pvp' && <PvpProgressPanel workspaceId={selected.id} characterId={params.get('character') ?? undefined} />}
            {selected && tab.key === 'upgrades' && <UpgradeAdvisorTab workspaceId={selected.id} characterId={character?.id} />}
            {selected && tab.key === 'leveling' && (
                <>
                    <RestedXpPanel key={`rested-xp-${selected.id}`} workspaceId={selected.id} />
                    <LevelingQueuePanel key={selected.id.toString()} workspaceId={selected.id} roster={characters}
                        renderTargetEditor={props => <LevelingTargetEditor workspaceId={selected.id} {...props} />} />
                    {!selected.isDemo && <QuestRewardPanel key={`rewards-${selected.id}`} workspaceId={selected.id} />}
                    {character && (
                        <>
                            <LevelingEtaPanel key={character.id.toString()} workspaceId={selected.id} characterId={character.id} showHistory />
                            <LevelingTab key={character.id.toString()} characterId={character.id} />
                            <LevelingInvestmentPanel key={`investment-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />
                            <PlayedTimePanel workspaceId={selected.id} characterId={character.id} />
                        </>
                    )}
                </>
            )}
            {selected && tab.key === 'quests' && <>
                <QuestTriagePanel workspaceId={selected.id} character={character} />
                <QuestItemNeedPanel key={selected.id.toString()} workspaceId={selected.id} />
                <WatchedQuestsPanel key={selected.id.toString()} workspaceId={selected.id} characters={characters} isDemo={selected.isDemo} />
                {character && <QuestsTab key={character.id.toString()} characterId={character.id} />}
            </>}
            {selected && tab.key === 'questOverlap' && <AltQuestOverlapPanel workspaceId={selected.id} />}
            {selected && character && tab.key === 'reputation' && <ReputationTab key={character.id.toString()} workspaceId={selected.id} characterId={character.id} />}
            {selected && character && tab.key === 'training' && <>
                <TrainingAssistantPanel key={`assistant-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />
                <TrainingVisitsPanel key={character.id.toString()} workspaceId={selected.id} characterId={character.id} level={character.level} isDemo={character.isDemo} />
                {character.isDemo && <TrainingTab key={`catalog-${character.id.toString()}`} characterId={character.id} />}
            </>}
            {selected && character && tab.key === 'forever' && <ForeverProgressionPanel key={character.id.toString()} characterId={character.id} detailed />}
    </>;

    return (
        <section className='progression-page'>
            <div className='progression-page__header'>
                <h1 className='progression-page__title'>{page.title}</h1>
                {tab.perCharacter && characters.length > 0 && character && (
                    <div className='progression-page__character'>
                        <label id={`${characterId}-label`} htmlFor={characterId}>{page.character}</label>
                        <Dropdown<string | null> id={characterId} aria-labelledby={`${characterId}-label`} placeholder='' value={character.id.toString()}
                            onChange={value => open(tab.key, value ?? character.id.toString())}
                            options={characters.map(c => ({ value: c.id.toString(), label: `${String(c.name)}${c.level != null ? ` (${c.level})` : ''}${c.isDemo ? page.demoSuffix : ''}` }))} />
                    </div>
                )}
            </div>
            <Tabs value={tab.key} onChange={value => open(value)} aria-label={page.sections} pt={{ list: { className: 'progression-page__tabs' } }}
                tabs={tabs.map(candidate => ({ id: candidate.key, label: page.tabs[candidate.key], content: candidate.key === tab.key ? content : null }))} />
        </section>
    );
};

const InstanceRunViews = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const text = useTranslation(dungeonSplitsText);
    const [view, setView] = useState('overview');
    return <Tabs aria-label={text.views} value={view} onChange={setView} tabs={[
        { id: 'overview', label: text.overview, content: view === 'overview' ? <>
            <RaidNightCostPanel workspaceId={workspaceId} isDemo={isDemo} />
            <InstanceRecapPanel workspaceId={workspaceId} />
        </> : null },
        { id: 'splits', label: text.tab, content: view === 'splits' ? <DungeonSplitsPanel workspaceId={workspaceId} /> : null },
    ]} />;
};
