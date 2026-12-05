// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { Box, MenuItem, Tab, Tabs, TextField, Typography } from '@mui/material';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { HubOverview } from './Hub/Overview/HubOverview';
import { ForeverProgressionPanel } from './ForeverMechanics/Observing/ForeverProgressionPanel';
import { GearTab } from './Gear/GearTab';
import { GearSetsPanel } from './Gear/GearSets/Listing/GearSetsPanel';
import { UpgradeAdvisorTab } from './Gear/UpgradeAdvisor/Comparing/UpgradeAdvisorTab';
import { LevelingTab } from './Leveling/LevelingTab';
import { PlayedTimePanel } from './Leveling/PlayedTime/PlayedTimePanel';
import { QuestsTab } from './Quests/QuestsTab';
import { ReputationTab } from './Reputation/ReputationTab';
import { RaidsTab } from './Raids/RaidsTab';
import { TrainingTab } from './Training/Needs/TrainingTab';

const tabs = [
    { key: 'hub', label: 'Overview', perCharacter: false },
    { key: 'gear', label: 'Gear', perCharacter: true },
    { key: 'upgrades', label: 'Upgrades', perCharacter: true },
    { key: 'leveling', label: 'Leveling', perCharacter: true },
    { key: 'quests', label: 'Quests & attunements', perCharacter: true },
    { key: 'reputation', label: 'Reputation', perCharacter: true },
    { key: 'raids', label: 'Raids', perCharacter: false },
    { key: 'training', label: 'Training', perCharacter: true },
    { key: 'forever', label: 'Forever', perCharacter: true },
];

/** Progression: hub overview plus per-character gear, leveling, quests, reputation training and Forever observations, and workspace raid plans. */
export const ProgressionPage = () => {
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

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 2, flexWrap: 'wrap' }}>
                <Typography variant='h1' component='h1'>Progression</Typography>
                {tab.perCharacter && characters.length > 0 && character && (
                    <TextField select size='small' label='Character' value={character.id.toString()} onChange={e => open(tab.key, e.target.value)} sx={{ minWidth: 220 }}>
                        {characters.map(c => <MenuItem key={c.id.toString()} value={c.id.toString()}>{String(c.name)}{c.level != null ? ` (${c.level})` : ''}{c.isDemo ? ' · demo' : ''}</MenuItem>)}
                    </TextField>
                )}
            </Box>
            <Tabs value={tab.key} onChange={(_, value) => open(value)} variant='scrollable' aria-label='Progression sections'>
                {tabs.map(candidate => <Tab key={candidate.key} value={candidate.key} label={candidate.label} />)}
            </Tabs>
            {!selected && <Typography color='text.secondary'>Select a workspace first.</Typography>}
            {selected && tab.key === 'hub' && <HubOverview workspaceId={selected.id} onOpen={open} />}
            {selected && tab.key === 'raids' && (
                <RaidsTab workspaceId={selected.id} isDemo={selected.isDemo} characters={characters.map(c => ({ id: c.id, name: String(c.name), isDemo: c.isDemo }))} />
            )}
            {selected && tab.perCharacter && !character && (
                <Typography color='text.secondary'>No characters yet. Load the demo workspace or import SavedVariables from Settings.</Typography>
            )}
            {selected && character && tab.key === 'gear' && <GearTab key={character.id.toString()} characterId={character.id} workspaceId={selected.id} />}
            {selected && character && tab.key === 'gear' && <GearSetsPanel key={`sets-${character.id.toString()}`} workspaceId={selected.id} characterId={character.id} />}
            {selected && tab.key === 'upgrades' && <UpgradeAdvisorTab workspaceId={selected.id} characterId={character?.id} />}
            {selected && character && tab.key === 'leveling' && <LevelingTab key={character.id.toString()} characterId={character.id} />}
            {selected && character && tab.key === 'leveling' && <PlayedTimePanel workspaceId={selected.id} characterId={character.id} />}
            {selected && character && tab.key === 'quests' && <QuestsTab key={character.id.toString()} characterId={character.id} />}
            {selected && character && tab.key === 'reputation' && <ReputationTab key={character.id.toString()} characterId={character.id} />}
            {selected && character && tab.key === 'training' && <TrainingTab key={character.id.toString()} characterId={character.id} />}
            {selected && character && tab.key === 'forever' && <ForeverProgressionPanel key={character.id.toString()} characterId={character.id} detailed />}
        </Box>
    );
};
