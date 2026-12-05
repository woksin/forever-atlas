// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Typography } from '@mui/material';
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

// Only these screens currently consume the ?character= filter.
const filterPaths = new Set(['/agenda', '/agenda/week', '/inventory', '/ledger', '/professions']);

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
        <Box sx={{ display: 'grid', gap: 1.5, justifyItems: 'start' }}>
            {!staysOnPage && <Typography>{actions.filterInventory}</Typography>}
            <CharacterFilterSelect characters={characters} filter={{ characterId, set: setDraft }} autoFocus />
            <Button variant='contained' onClick={apply}>{actions.applyCharacter}</Button>
        </Box>
    );
};

interface PaletteActionFormProps {
    action: PaletteAction['id'];
    workspace: Workspace;
    characters: CharacterNames;
    initialCharacterId?: string;
    onDone: () => void;
}

const ActionFields = ({ action, workspace, characters, initialCharacterId, onDone }: PaletteActionFormProps) => {
    const workspaceId = workspace.id.toString();
    const form = { workspaceId, characters, initialCharacterId, onSaved: onDone };

    switch (action) {
        case 'reminder': return <CreateReminderForm {...form} autoFocus />;
        case 'farmSession': return <LogSessionForm {...form} formOnly />;
        case 'goldGoal': return <GoldGoalsPanel {...form} formOnly />;
        case 'characterFilter': return <SwitchCharacterFilter workspaceId={workspaceId} characters={characters} onDone={onDone} />;
        case 'recap': return <RecapFilters workspaceId={workspace.id} isDemo={workspace.isDemo} copyOnly />;
        case 'ledgerEntry': return <RecordEntryForm {...form} autoFocus />;
        case 'visitDigest': return null;
    }
};

interface PaletteActionViewProps {
    action: PaletteAction['id'];
    workspace: Workspace;
    directory: CharacterDirectoryEntry[];
    onDone: () => void;
}

export const PaletteActionForm = ({ action, workspace, directory, onDone }: PaletteActionViewProps) => {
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
            <Typography variant='body2' color='text.secondary'>
                {shell.workspace}: {workspace.name}{workspace.isDemo && ` · ${search.sampleData}`}
            </Typography>
            <ActionFields action={action} workspace={workspace} characters={characters} initialCharacterId={initialCharacterId} onDone={onDone} />
        </>
    );
};
