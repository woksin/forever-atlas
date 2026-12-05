// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useNow } from '../../Agenda/useNow';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { formatDateTime } from '../../Design/DisplayPreferences';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { RaidPlansInWorkspace } from '../Raids/Plans/Plans';
import { RaidPrepAssignmentForm } from './Assigning/RaidPrepAssignmentForm';
import { RaidPrepChecklistView } from './Readiness/RaidPrepChecklistView';
import { RaidPrepInWorkspace } from './Readiness/Readiness';
import { RaidPrepTemplateForm } from './Templates/RaidPrepTemplateForm';

const WorkspaceRaidPrep = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const args = { workspaceId };
    const [prep] = RaidPrepInWorkspace.use(args);
    const [roster] = CharactersInWorkspace.use(args);
    const [raids] = RaidPlansInWorkspace.use(args);
    const { preferences } = useAccessibility();
    const now = useNow();
    const names = useItemNames(isDemo ? undefined : workspaceId);
    const overview = prep.data.find(data => data.workspaceId.toString() === workspaceId.toString());
    const characters = roster.data.filter(character => character.workspaceId.toString() === workspaceId.toString())
        .map(character => ({ id: character.id.toString(), name: character.name.toString() }));
    const plans = raids.data.filter(plan => plan.workspaceId.toString() === workspaceId.toString());
    const charactersById = new Map(characters.map(character => [character.id, character.name]));
    const plansById = new Map(plans.map(plan => [plan.id.toString(), plan]));

    return (
        <QueryState {...prep} isEmpty={!overview} emptyMessage='No raid prep workspace data is available.'>
            {overview && <>
                <QueryState {...roster}>
                    <RaidPrepTemplateForm workspaceId={workspaceId} templates={overview.templates} characters={characters} />
                    <QueryState {...raids}>
                        <RaidPrepAssignmentForm workspaceId={workspaceId} templates={overview.templates} characters={characters} raids={plans} />
                    </QueryState>
                </QueryState>
                <Typography component='h2' variant='h2'>Character readiness</Typography>
                <Typography variant='body2' color='text.secondary'>
                    Readiness uses bags and bank snapshots up to seven days old; a fresh, non-COD mailbox counts for its own character when the workspace availability policy counts mail (Inventory), otherwise it must be collected first. Auction listings never count. Locations may have been observed at different times.
                    A shortage is confirmed only when bags and bank (and mail, when the policy counts it) are fresh and complete.
                </Typography>
                {overview.checklists.length === 0 && <Typography color='text.secondary'>No checklists are assigned in this workspace yet.</Typography>}
                {overview.checklists.map(checklist => {
                    const linked = checklist.assignment.raidPlanId;
                    const plan = linked && plansById.get(linked.toString());
                    const raid = plan ? `${plan.contentName} · ${formatDateTime(plan.plannedAt, preferences.timeFormat)}${plan.cancelled ? ' · Cancelled' : ''}` : linked ? 'Linked raid plan unavailable' : undefined;
                    return <RaidPrepChecklistView key={checklist.assignment.id.toString()} workspaceId={workspaceId} checklist={checklist} names={names}
                        character={charactersById.get(checklist.assignment.characterId.toString()) ?? 'Unknown character'} raid={raid} now={now} />;
                })}
            </>}
        </QueryState>
    );
};

export const RaidPrepPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack component='section' spacing={2.5}>
            <Typography component='h1' variant='h1'>Raid prep</Typography>
            {selected ? <WorkspaceRaidPrep key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} /> : isFailed
                ? <Alert severity='error'>Workspaces could not be loaded.</Alert>
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'Choose or create a workspace to plan raid prep.'}</Typography>}
        </Stack>
    );
};
