// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { maxFriends, readFriendSplits, writeFriendSplits } from './friendSplitsStorage';
import type { SplitDocument } from './SplitDocument';
import { readSplitsFile } from './splitsFile';

export const useFriendSplits = (workspaceId: string | undefined) => {
    const [friends, setFriends] = useState(() => workspaceId ? readFriendSplits(workspaceId) : []);
    const [error, setError] = useState<'tooLarge' | 'invalidFile' | 'friendLimit' | 'storageFailed'>();
    const [busy, setBusy] = useState(false);
    const pending = useRef<AbortController | undefined>(undefined);
    useEffect(() => () => pending.current?.abort(), []);

    const save = (next: SplitDocument[]) => {
        if (!workspaceId || !writeFriendSplits(workspaceId, next)) {
            setError('storageFailed');
            return;
        }
        setFriends(next);
        setError(undefined);
    };

    const importFile = async (file: File) => {
        if (pending.current) return;
        if (friends.length >= maxFriends) {
            setError('friendLimit');
            return;
        }
        const request = new AbortController();
        pending.current = request;
        setError(undefined);
        setBusy(true);
        const result = await readSplitsFile(file);
        pending.current = undefined;
        if (request.signal.aborted) return;
        setBusy(false);
        if (result.kind === 'accepted') save([...friends, result.splits]);
        else setError(result.kind);
    };

    const remove = (index: number) => {
        if (!pending.current) save(friends.filter((_, position) => position !== index));
    };

    return { friends, importFile, remove, error, busy };
};
