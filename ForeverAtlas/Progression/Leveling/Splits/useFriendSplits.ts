// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { recentlyDeletedWorkspace } from '../../../Workspaces/Workspace/Erasure/WorkspaceErasure';
import { clearFriendSplits, friendSplitsKey, readFriendSplits, updateFriendSplits } from './friendSplitsStorage';
import { readSplitsFile } from './splitsFile';

const empty = { kind: 'ready' as const, friends: [] };
const deleted = { kind: 'workspaceDeleted' as const, friends: [] };
const readWorkspace = (workspaceId: string | undefined) => {
    if (!workspaceId) return empty;
    return recentlyDeletedWorkspace() === workspaceId ? deleted : readFriendSplits(workspaceId);
};

export const useFriendSplits = (workspaceId: string | undefined) => {
    const [stored, setStored] = useState(() => readWorkspace(workspaceId));
    const [error, setError] = useState<'tooLarge' | 'invalidFile' | 'readFailed' | 'friendLimit' | 'storageFailed'>();
    const [status, setStatus] = useState<'imported' | 'removed' | 'alreadyRemoved' | 'cleared'>();
    const [busy, setBusy] = useState(false);
    const pending = useRef<AbortController | undefined>(undefined);

    useEffect(() => {
        if (!workspaceId) return;
        const key = friendSplitsKey(workspaceId);
        const refresh = (event: StorageEvent) => {
            if (event.key === key || event.key === null) setStored(readWorkspace(workspaceId));
        };
        window.addEventListener('storage', refresh);
        return () => {
            window.removeEventListener('storage', refresh);
            pending.current?.abort();
        };
    }, [workspaceId]);

    const writableWorkspace = () => {
        if (!workspaceId) return undefined;
        if (recentlyDeletedWorkspace() !== workspaceId) return workspaceId;
        setStored(deleted);
        return undefined;
    };

    const apply = (change: Parameters<typeof updateFriendSplits>[1]) => {
        const id = writableWorkspace();
        if (!id) return;
        const result = updateFriendSplits(id, change);
        const { kind, friends } = result;
        setStored({ kind: kind === 'storageUnreadable' ? kind : 'ready', friends });
        setError(kind === 'storageFailed' || kind === 'friendLimit' ? kind : undefined);
        setStatus(kind === 'imported' || kind === 'removed' || kind === 'alreadyRemoved' ? kind : undefined);
        return result;
    };

    const importFile = async (file: File) => {
        if (pending.current) return;
        const request = new AbortController();
        pending.current = request;
        setError(undefined);
        setStatus(undefined);
        setBusy(true);
        const result = await readSplitsFile(file);
        pending.current = undefined;
        if (request.signal.aborted) return;
        setBusy(false);
        if (result.kind === 'accepted') apply({ add: result.splits });
        else setError(result.kind);
    };

    const remove = (id: string) => !pending.current ? apply({ remove: id }) : undefined;

    const clear = () => {
        if (pending.current) return false;
        const id = writableWorkspace();
        if (!id) return false;
        if (!clearFriendSplits(id)) {
            setError('storageFailed');
            return false;
        }
        setStored(empty);
        setError(undefined);
        setStatus('cleared');
        return true;
    };

    return { stored, importFile, remove, clear, error, status, busy };
};
