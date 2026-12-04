// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { AllWorkspaces, Workspace } from './Listing';

const storageKey = 'forever-atlas.workspace';

export interface SelectedWorkspace {
    workspaces: Workspace[];
    isLoading: boolean;
    isFailed: boolean;
    selected?: Workspace;
    select: (id: string) => void;
}

/** Selected workspace: URL `?workspace=<id>` first, then localStorage, then the first workspace. */
export const useSelectedWorkspace = (): SelectedWorkspace => {
    const [result] = AllWorkspaces.use();
    const [params, setParams] = useSearchParams();
    const workspaces = result.data;
    const wanted = params.get('workspace') ?? localStorage.getItem(storageKey);
    const selected = workspaces.find(w => w.id.toString() === wanted) ?? workspaces[0];
    const selectedId = selected?.id.toString();

    useEffect(() => {
        if (selectedId) localStorage.setItem(storageKey, selectedId);
    }, [selectedId]);

    const select = useCallback((id: string) => {
        localStorage.setItem(storageKey, id);
        setParams(previous => { const next = new URLSearchParams(previous); next.set('workspace', id); return next; });
    }, [setParams]);

    return {
        workspaces,
        isLoading: result.isPerforming && !result.hasData,
        isFailed: !result.isSuccess && !result.isPerforming,
        selected,
        select,
    };
};
