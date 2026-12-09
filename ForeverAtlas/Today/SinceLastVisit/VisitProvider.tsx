// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { VisitContext, type VisitDigest } from './visitContext';

interface Visit {
    current: Date;
    previous?: Date;
    visibility?: VisitDigest['visibility'];
}

const storageKey = (workspaceId: string) => `forever-atlas.last-visit.${workspaceId}`;

const readLastVisit = (key: string): Date | undefined => {
    try {
        const stored = localStorage.getItem(key);
        if (!stored) return undefined;
        const date = new Date(stored);
        return Number.isFinite(+date) && date.toISOString() === stored ? date : undefined;
    } catch {
        return undefined;
    }
};

const captureVisit = (workspaceId: string): Visit => {
    const current = new Date();
    const previous = readLastVisit(storageKey(workspaceId));
    return { current, previous: previous && previous < current ? previous : undefined };
};

const VisitCapture = ({ workspaceId, onVisit }: { workspaceId: string; onVisit: (id: string, visit: Visit) => void }) => {
    const [visit] = useState(() => captureVisit(workspaceId));
    useEffect(() => {
        const key = storageKey(workspaceId);
        const stored = readLastVisit(key);
        try {
            if (!stored || stored < visit.current) localStorage.setItem(key, visit.current.toISOString());
        } catch {
            // Storage may be blocked or full; the digest is best-effort and stays browser-local.
        }
        onVisit(workspaceId, visit);
    }, [onVisit, visit, workspaceId]);
    return null;
};

const toDigest = (workspaceId: string | undefined, visit: Visit | undefined, changeVisibility: (visibility: VisitDigest['visibility']) => void): VisitDigest | undefined => {
    if (!workspaceId || !visit?.previous) return undefined;
    return {
        workspaceId,
        previous: visit.previous,
        current: visit.current,
        visibility: visit.visibility,
        dismiss: () => changeVisibility('dismissed'),
        reopen: () => changeVisibility('opened'),
    };
};

/** Remembers the first opening of each workspace in this app session, including on non-Today routes. */
export const VisitProvider = ({ children }: { children: ReactNode }) => {
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    const [visits, setVisits] = useState<Record<string, Visit>>({});
    const visit = workspaceId ? visits[workspaceId] : undefined;
    const onVisit = useCallback((id: string, captured: Visit) => {
        setVisits(previous => previous[id] ? previous : { ...previous, [id]: captured });
    }, []);
    const changeVisibility = (visibility: VisitDigest['visibility']) => {
        if (workspaceId && visit) setVisits(previous => ({ ...previous, [workspaceId]: { ...previous[workspaceId], visibility } }));
    };
    return (
        <VisitContext.Provider value={toDigest(workspaceId, visit, changeVisibility)}>
            {workspaceId && !visit && <VisitCapture key={workspaceId} workspaceId={workspaceId} onVisit={onVisit} />}
            {children}
        </VisitContext.Provider>
    );
};
