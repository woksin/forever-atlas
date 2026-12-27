// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dialog } from '@cratis/components/Dialogs';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { SelectedWorkspace, useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { layoutText } from '../layoutText';
import { PaletteAction } from './PaletteAction';
import { PaletteActionForm } from './PaletteActionForm';
import { PaletteRequest, rememberPaletteRequest } from './paletteRequest';
import { PaletteSearch } from './PaletteSearch';
import { QuickEntry } from './quickEntry';
import './Search.css';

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
    prefill?: QuickEntry;
    onDone: () => void;
}

const ActionPane = ({ action, workspace, expectedWorkspaceId, prefill, onDone }: ActionPaneProps) => {
    const { search } = useTranslation(layoutText);
    const { selected, workspaceId, characters } = workspace;
    const unavailable = expectedWorkspaceId !== workspaceId ? search.actions.workspaceChanged : action.disabledReason;
    return (
        <div className='palette-actions'>
            {selected && !unavailable
                ? <PaletteActionForm action={action.id} workspace={selected} directory={characters} prefill={prefill} onDone={onDone} />
                : <div role='alert'><Message severity='info' text={unavailable ?? search.actions.noWorkspace} live={false} /></div>}
        </div>
    );
};

/** The command palette dialog: titled by the open action, or by the search; full screen below the `sm` breakpoint (Search.css). */
export const PaletteContent = ({ initial, onClose }: { initial?: PaletteRequest; onClose: () => void }) => {
    const { search } = useTranslation(layoutText);
    const workspace = usePaletteWorkspace(search);
    const { workspaceId, selected, characters, characterStatus, actions } = workspace;
    const [chosen, setOpened] = useState<{ action: PaletteAction['id']; workspaceId: string; prefill?: QuickEntry }>();
    // Text typed before the workspace is known; the search starts over with it once it is.
    const [typedEarly, setTypedEarly] = useState('');
    // A repeated action opens as soon as the workspace is known.
    const opened = chosen ?? (initial && workspaceId ? { action: initial.action, workspaceId, prefill: initial.prefill } : undefined);
    const activeAction = actions.find(action => action.id === opened?.action);

    const openAction = (id: PaletteAction['id'], prefill?: QuickEntry) => {
        if (!workspaceId) return;
        rememberPaletteRequest({ action: id, prefill });
        setOpened({ action: id, workspaceId, prefill });
    };

    return (
        <Dialog
            title={activeAction?.label ?? search.title}
            className='palette-dialog'
            width='600px'
            dismissable
            buttons={<Button variant='ghost' onClick={onClose} label={search.close} />}
            onClose={() => { onClose(); }}>
            {activeAction ? (
                <ActionPane action={activeAction} workspace={workspace} expectedWorkspaceId={opened?.workspaceId} prefill={opened?.prefill} onDone={onClose} />
            ) : (
                <PaletteSearch key={workspaceId} initialQuery={typedEarly} onQuery={workspaceId ? undefined : setTypedEarly} selected={selected} characters={characters} characterStatus={characterStatus} actions={actions} onAction={openAction} onNavigate={onClose} />
            )}
        </Dialog>
    );
};
