// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { useLocation, useMatch, useNavigate, useSearchParams } from 'react-router-dom';
import { CreateReminderForm } from '../../Agenda/Reminders/Creating/CreateReminderForm';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import { useCharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { farmingText } from '../../Farming/farmingText';
import { LogSessionForm } from '../../Farming/Sessions/Logging/LogSessionForm';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { GoldGoalsPanel } from '../../Goals/Gold/GoldGoalsPanel';
import { RecordEntryForm } from '../../Ledger/Entries/Recording/RecordEntryForm';
import { RecapFilters } from '../../Recap/RecapPage';
import { Workspace } from '../../Workspaces/Workspace/Listing/Listing';
import { layoutText } from '../layoutText';
import { PaletteAction } from './PaletteAction';
import { copperToGoldText, QuickEntry } from './quickEntry';
import './Search.css';

// Only these screens currently consume the ?character= filter.
const filterPaths = new Set(['/agenda', '/agenda/lockouts', '/agenda/week', '/inventory', '/ledger', '/professions']);

const SwitchCharacterFilter = ({ workspaceId, characters, onDone }: { workspaceId: string; characters: CharacterNames; onDone: () => void }) => {
    const { search: { actions } } = useTranslation(layoutText);
    const { pathname } = useLocation();
    const navigate = useNavigate();
    const filter = useCharacterFilter(characters);
    const [draft, setDraft] = useState(filter.characterId);
    const staysOnPage = filterPaths.has(pathname.toLowerCase().replace(/\/+$/, ''));
    const characterId = characters.options.some(option => option.id === draft) ? draft : undefined;

    const apply = () => {
        if (staysOnPage) filter.set(characterId);
        else {
            const params = new URLSearchParams({ workspace: workspaceId });
            if (characterId) params.set('character', characterId);
            navigate({ pathname: '/inventory', search: `?${params}` });
        }
        onDone();
    };

    return (
        <div className='palette-action-fields'>
            {!staysOnPage && <p className='palette-body'>{actions.filterInventory}</p>}
            <CharacterFilterSelect characters={characters} filter={{ characterId, set: setDraft }} autoFocus />
            <Button onClick={apply} label={actions.applyCharacter} />
        </div>
    );
};

interface PaletteActionFormProps {
    action: PaletteAction['id'];
    workspace: Workspace;
    characters: CharacterNames;
    initialCharacterId?: string;
    prefill?: QuickEntry;
    onDone: () => void;
}

const ActionFields = ({ action, workspace, characters, initialCharacterId, prefill, onDone }: PaletteActionFormProps) => {
    const workspaceId = workspace.id.toString();
    const form = { workspaceId, characters, initialCharacterId, onSaved: onDone };

    switch (action) {
        case 'reminder': return <CreateReminderForm {...form} autoFocus prefill={prefill?.kind === 'reminder' ? prefill : undefined} />;
        case 'farmSession': return <LogSessionForm {...form} formOnly prefill={prefill?.kind === 'farmSession'
            ? { startText: prefill.startText, endText: prefill.endText, goldText: prefill.copper ? copperToGoldText(prefill.copper) : '', note: prefill.note } : undefined} />;
        case 'goldGoal': return <GoldGoalsPanel {...form} formOnly prefill={prefill?.kind === 'goldGoal'
            ? { name: prefill.name, target: copperToGoldText(prefill.copper), deadline: prefill.deadline } : undefined} />;
        case 'characterFilter': return <SwitchCharacterFilter workspaceId={workspaceId} characters={characters} onDone={onDone} />;
        case 'recap': return <RecapFilters workspaceId={workspace.id} isDemo={workspace.isDemo} copyOnly />;
        case 'ledgerEntry': return <RecordEntryForm {...form} autoFocus prefill={prefill?.kind === 'ledgerEntry'
            ? { direction: prefill.direction, amountText: copperToGoldText(prefill.copper), description: prefill.description } : undefined} />;
        case 'visitDigest': return null;
    }
};

interface PaletteActionViewProps {
    action: PaletteAction['id'];
    workspace: Workspace;
    directory: CharacterDirectoryEntry[];
    prefill?: QuickEntry;
    onDone: () => void;
}

export const PaletteActionForm = ({ action, workspace, directory, prefill, onDone }: PaletteActionViewProps) => {
    const { search, shell } = useTranslation(layoutText);
    const { common } = useTranslation(farmingText);
    const [params] = useSearchParams();
    const characterPage = useMatch('/characters/:id');
    const options = directory.map(character => ({ id: character.id.toString(), name: character.name }));
    const characters: CharacterNames = {
        options,
        nameOf: id => id ? options.find(option => option.id === id.toString())?.name ?? common.unknownCharacter : common.account,
    };
    const initialCharacterId = [params.get('character'), characterPage?.params.id]
        .find(id => options.some(option => option.id === id)) ?? undefined;

    return (
        <>
            <p className='palette-text palette-text--secondary'>
                {shell.workspace}: {workspace.name}{workspace.isDemo && ` · ${search.sampleData}`}
            </p>
            <ActionFields action={action} workspace={workspace} characters={characters} initialCharacterId={initialCharacterId} prefill={prefill} onDone={onDone} />
        </>
    );
};
