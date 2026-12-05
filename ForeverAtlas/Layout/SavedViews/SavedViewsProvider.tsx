// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, ReactNode, useContext, useEffect, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SavedView } from './SavedView';
import { savedViewFilters } from './savedViewFilters';
import { SavedViewLink } from './SavedViewLink';
import { SavedViewPath } from './SavedViewPath';
import { readSavedViews, savedViewStorageKey, validSavedViewName, writeSavedViews } from './savedViewStorage';
import { useSavedViewLinks } from './useSavedViewLinks';

interface SavedViewsContextValue {
    workspaceId?: string;
    links: SavedViewLink[];
    create: (name: string, path: SavedViewPath, search: string) => boolean;
    rename: (id: string, name: string) => boolean;
    remove: (id: string) => boolean;
    /** Removes several views in one write: all of them or, when the browser refuses the write, none. */
    removeMany: (ids: readonly string[]) => boolean;
}

const SavedViewsContext = createContext<SavedViewsContextValue | undefined>(undefined);

export const useSavedViews = () => {
    const context = useContext(SavedViewsContext);
    if (!context) throw new Error('Saved views must be used inside SavedViewsProvider.');
    return context;
};

const useStoredViews = (key: string | undefined) => {
    const [stored, setStored] = useState<{ key: string; views: SavedView[] }>();

    useEffect(() => {
        if (!key) return;
        const reload = () => setStored({ key, views: readSavedViews(key) });
        const sync = (event: StorageEvent) => {
            if (event.key === key || event.key === null) reload();
        };
        window.addEventListener('storage', sync);
        reload();
        return () => window.removeEventListener('storage', sync);
    }, [key]);

    const update = (change: (views: SavedView[]) => SavedView[]) => {
        if (!key) return false;
        const views = writeSavedViews(key, change);
        if (!views) return false;
        setStored({ key, views });
        return true;
    };

    const views = stored?.key === key ? stored?.views ?? [] : [];
    return { views, update };
};

export const SavedViewsProvider = ({ children }: { children: ReactNode }) => {
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    const { views, update } = useStoredViews(workspaceId && savedViewStorageKey(workspaceId));
    const links = useSavedViewLinks(selected, views);

    const create = (name: string, path: SavedViewPath, search: string) => {
        const trimmed = name.trim();
        if (!validSavedViewName(trimmed)) return false;
        const query = savedViewFilters(path, search).toString();
        return update(views => [...views, { id: Guid.create().toString(), name: trimmed, path, query }]);
    };

    const rename = (id: string, name: string) => {
        const trimmed = name.trim();
        return validSavedViewName(trimmed) && update(views => views.map(view => view.id === id ? { ...view, name: trimmed } : view));
    };

    const remove = (id: string) => update(views => views.filter(view => view.id !== id));
    const removeMany = (ids: readonly string[]) => update(views => views.filter(view => !ids.includes(view.id)));

    return <SavedViewsContext.Provider value={{ workspaceId, links, create, rename, remove, removeMany }}>{children}</SavedViewsContext.Provider>;
};
