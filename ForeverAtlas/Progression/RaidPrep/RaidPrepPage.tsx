// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Stack, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useSearchParams } from 'react-router-dom';
import { useNow } from '../../Agenda/useNow';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { formatDateTime } from '../../Design/DisplayPreferences';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { EncounterNotesEditor } from '../EncounterPrep/EncounterNotesEditor';
import { EncounterNotesForRun } from '../EncounterPrep/EncounterNotesForRun';
import { EncounterPrepInWorkspace } from '../EncounterPrep/Listing/Listing';
import { RaidPlansInWorkspace, type RaidPlan } from '../Raids/Plans/Plans';
import { RaidPrepAssignmentForm } from './Assigning/RaidPrepAssignmentForm';
import { GuildPointsSummary } from '../../Agenda/GuildPoints/GuildPointsSummary';
import { GroupRunPrepCard } from './GroupRun/GroupRunPrepCard';
import { RaidPrepChecklistView } from './Readiness/RaidPrepChecklistView';
import { RaidPrepInWorkspace } from './Readiness/Readiness';
import { RaidPrepTemplateForm } from './Templates/RaidPrepTemplateForm';
import { raidPrepText } from './raidPrepText';

const planAllowsRestock = (plan: RaidPlan | undefined, characterId: string): boolean => !!plan && !plan.cancelled &&
    (plan.characters.length === 0 || plan.characters.some(character => character.toString() === characterId));

interface WorkspaceRaidPrepProps {
    workspaceId: Guid;
    isDemo: boolean;
    requestedCharacterId?: string;
    requestedPlanId?: string;
    requestedNote?: string;
}

const WorkspaceRaidPrep = ({ workspaceId, isDemo, requestedCharacterId, requestedPlanId, requestedNote }: WorkspaceRaidPrepProps) => {
    const { page: text } = useTranslation(raidPrepText);
    const args = { workspaceId };
    const [prep] = RaidPrepInWorkspace.use(args);
    const [roster] = CharactersInWorkspace.use(args);
    const [raids] = RaidPlansInWorkspace.use(args);
    const [notes] = EncounterPrepInWorkspace.when(!isDemo).use(isDemo ? undefined : args);
    const encounterNotes = !isDemo && notes.isAuthorized && notes.isSuccess && (notes.hasData || !notes.isPerforming)
        ? notes.data.filter(row => row.workspaceId.toString() === workspaceId.toString()) : undefined;
    const { preferences } = useAccessibility();
    const locale = useLocale()?.formatLocale;
    const now = useNow();
    const names = useItemNames(isDemo ? undefined : workspaceId);
    const overview = prep.data.find(data => data.workspaceId.toString() === workspaceId.toString());
    const characters = roster.data.filter(character => character.workspaceId.toString() === workspaceId.toString())
        .map(character => ({ id: character.id.toString(), name: character.name.toString() }));
    const plans = raids.data.filter(plan => plan.workspaceId.toString() === workspaceId.toString());
    const charactersById = new Map(characters.map(character => [character.id, character.name]));
    const plansById = new Map(plans.map(plan => [plan.id.toString(), plan]));

    return (
        <>
            {!isDemo && <QueryState {...notes} isEmpty={false}>
                {encounterNotes && <EncounterNotesEditor workspaceId={workspaceId} rows={encounterNotes} requestedNote={requestedNote} />}
            </QueryState>}
            <GroupRunPrepCard workspaceId={workspaceId} roster={roster} raids={raids} prep={prep} names={names} now={now} isDemo={isDemo}
                requestedCharacterId={requestedCharacterId} requestedPlanId={requestedPlanId} encounterNotes={encounterNotes} />
            {!isDemo && <GuildPointsSummary workspaceId={workspaceId} characters={characters} />}
            <QueryState {...prep} isEmpty={!overview} emptyMessage={text.noData}>
                {overview && <>
                    <QueryState {...roster}>
                        <RaidPrepTemplateForm workspaceId={workspaceId} templates={overview.templates} characters={characters} />
                        <QueryState {...raids}>
                            <RaidPrepAssignmentForm workspaceId={workspaceId} templates={overview.templates} characters={characters} raids={plans} />
                        </QueryState>
                    </QueryState>
                    <Typography component='h2' variant='h2'>{text.readiness}</Typography>
                    <Typography variant='body2' color='text.secondary'>
                        {text.policy}
                    </Typography>
                    {overview.checklists.length === 0 && <Typography color='text.secondary'>{text.noChecklists}</Typography>}
                    {overview.checklists.map(checklist => {
                        const linked = checklist.assignment.raidPlanId;
                        const plan = linked ? plansById.get(linked.toString()) : undefined;
                        const raid = plan ? fillTemplate(text.raid, { content: plan.contentName, when: formatDateTime(plan.plannedAt, preferences.timeFormat, locale), cancelled: plan.cancelled ? text.cancelled : '' }) : linked ? text.linkedUnavailable : undefined;
                        const characterId = checklist.assignment.characterId.toString();
                        const canRestock = charactersById.has(characterId) && (!linked || planAllowsRestock(plan, characterId));
                        return <RaidPrepChecklistView key={checklist.assignment.id.toString()} workspaceId={workspaceId} checklist={checklist} names={names}
                            character={charactersById.get(characterId) ?? text.unknownCharacter} raid={raid} now={now} canRestock={canRestock}
                            encounterNotes={encounterNotes && plan && <EncounterNotesForRun rows={encounterNotes}
                                instance={plan.contentName} build={plan.gameBuild?.toString()} />} />;
                    })}
                </>}
            </QueryState>
        </>
    );
};

export const RaidPrepPage = () => {
    const { page: text } = useTranslation(raidPrepText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const [params] = useSearchParams();
    const characterId = params.get('character') ?? undefined;
    const raidPlanId = params.get('plan') ?? undefined;
    const note = params.get('encounter') ?? undefined;
    return (
        <Stack component='section' spacing={2.5}>
            <Typography component='h1' variant='h1'>{text.title}</Typography>
            {selected ? <WorkspaceRaidPrep key={`${selected.id}:${characterId ?? ''}:${raidPlanId ?? ''}:${note ?? ''}`} workspaceId={selected.id} isDemo={selected.isDemo}
                requestedCharacterId={characterId} requestedPlanId={raidPlanId} requestedNote={note} /> : isFailed
                ? <Alert severity='error'>{text.workspacesFailed}</Alert>
                : <Typography color='text.secondary'>{isLoading ? text.loading : text.chooseWorkspace}</Typography>}
        </Stack>
    );
};
