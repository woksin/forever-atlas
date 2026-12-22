// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { keptChoice } from '../../../Design/keptChoice';
import { AllWorkspaces, Workspace } from './Listing';

const storageKey = 'forever-atlas.workspace';

export interface SelectedWorkspace {
    workspaces: Workspace[];
    isLoading: boolean;
    isFailed: boolean;
    selected?: Workspace;
    /** Set when the requested workspace is not in the list and `selected` is the fallback. */
    isLost: boolean;
    select: (id: string) => void;
}

/** Selected workspace: URL `?workspace=<id>` first, then localStorage, then the first workspace. */
export const useSelectedWorkspace = (): SelectedWorkspace => {
    const [result] = AllWorkspaces.use();
    const [params, setParams] = useSearchParams();
    const workspaces = result.data;
    const linked = params.get('workspace');
    const wanted = linked ?? localStorage.getItem(storageKey);
    const selected = workspaces.find(w => w.id.toString() === wanted) ?? workspaces[0];
    const selectedId = selected?.id.toString();
    const isFailed = !result.isSuccess && !result.isPerforming;
    // An answer that is not ready says nothing about which workspaces exist, so it must not read as none.
    const isLoading = !isFailed && !result.hasData && (result.isPerforming || !result.isReady);
    // Only a workspace named in the link counts as lost; a saved workspace that no longer exists was erased, so the fallback replaces it.
    const isLost = !!keptChoice(linked, workspaces.map(w => w.id.toString()), selectedId ?? '', !isLoading && workspaces.length > 0).lost;

    // An unknown workspace in a link does not overwrite the saved workspace.
    useEffect(() => {
        if (selectedId && (!linked || selectedId === linked)) localStorage.setItem(storageKey, selectedId);
    }, [selectedId, linked]);

    const select = useCallback((id: string) => {
        localStorage.setItem(storageKey, id);
        setParams(previous => { const next = new URLSearchParams(previous); next.set('workspace', id); return next; });
    }, [setParams]);

    return {
        workspaces,
        isLoading,
        isFailed,
        selected,
        isLost,
        select,
    };
};
