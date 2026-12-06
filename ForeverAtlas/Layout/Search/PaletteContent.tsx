// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, DialogActions, DialogContent, DialogTitle } from '@mui/material';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { SelectedWorkspace, useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { layoutText } from '../layoutText';
import { PaletteAction } from './PaletteAction';
import { PaletteActionForm } from './PaletteActionForm';
import { PaletteSearch } from './PaletteSearch';

type SearchText = ReturnType<typeof layoutText.forLocale>['search'];
type Directory = ReturnType<typeof CharactersInWorkspace.use>[0];

const directoryStatus = (workspace: SelectedWorkspace, directory: Directory, text: SearchText): string => {
    if (workspace.isLoading) return text.loading;
    if (workspace.isFailed) return text.failed;
    if (!workspace.selected) return text.selectWorkspace;
    if (directory.isPerforming && !directory.hasData) return text.loading;
    if (!directory.isAuthorized) return text.unauthorized;
    return directory.isSuccess ? '' : text.failed;
};

const matchingCharacters = (workspaceId: string | undefined, directory: Directory) => {
    if (!directory.isAuthorized || !directory.isSuccess) return [];
    return directory.data.filter(character => character.workspaceId.toString() === workspaceId);
};

const describeActions = (text: SearchText['actions'], workspaceUnavailable?: string, characterUnavailable?: string): PaletteAction[] =>
    (Object.keys(text.labels) as PaletteAction['id'][]).map(id => ({
        id,
        label: text.labels[id],
        disabledReason: workspaceUnavailable ?? (id === 'characterFilter' ? characterUnavailable : undefined),
    }));

const usePaletteWorkspace = (search: SearchText) => {
    const workspace = useSelectedWorkspace();
    const { selected } = workspace;
    const [directory] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const workspaceId = selected?.id.toString();
    const characters = matchingCharacters(workspaceId, directory);
    const characterStatus = directoryStatus(workspace, directory, search);
    const actions = describeActions(search.actions,
        selected ? undefined : search.actions.noWorkspace,
        characters.length ? undefined : characterStatus || search.actions.noCharacters);
    return { workspaceId, selected, characters, characterStatus, actions };
};

interface ActionPaneProps {
    action: PaletteAction;
    workspace: ReturnType<typeof usePaletteWorkspace>;
    expectedWorkspaceId?: string;
    onDone: () => void;
}

const ActionPane = ({ action, workspace, expectedWorkspaceId, onDone }: ActionPaneProps) => {
    const { search } = useTranslation(layoutText);
    const { selected, workspaceId, characters } = workspace;
    const unavailable = expectedWorkspaceId !== workspaceId ? search.actions.workspaceChanged : action.disabledReason;
    return (
        <DialogContent sx={{ display: 'grid', alignContent: 'start', gap: 2 }}>
            {selected && !unavailable
                ? <PaletteActionForm action={action.id} workspace={selected} directory={characters} onDone={onDone} />
                : <Alert severity='info'>{unavailable ?? search.actions.noWorkspace}</Alert>}
        </DialogContent>
    );
};

export const PaletteContent = ({ titleId, onClose }: { titleId: string; onClose: () => void }) => {
    const { search } = useTranslation(layoutText);
    const workspace = usePaletteWorkspace(search);
    const { workspaceId, selected, characters, characterStatus, actions } = workspace;
    const [opened, setOpened] = useState<{ action: PaletteAction['id']; workspaceId: string }>();
    const activeAction = actions.find(action => action.id === opened?.action);

    const openAction = (id: PaletteAction['id']) => {
        if (workspaceId) setOpened({ action: id, workspaceId });
    };

    return (
        <>
            <DialogTitle id={titleId}>{activeAction?.label ?? search.title}</DialogTitle>
            {activeAction ? (
                <ActionPane action={activeAction} workspace={workspace} expectedWorkspaceId={opened?.workspaceId} onDone={onClose} />
            ) : (
                <PaletteSearch key={workspaceId} selected={selected} characters={characters} characterStatus={characterStatus} actions={actions} onAction={openAction} onNavigate={onClose} />
            )}
            <DialogActions><Button onClick={onClose}>{search.close}</Button></DialogActions>
        </>
    );
};
