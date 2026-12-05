// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useRef } from 'react';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { NotificationCandidate } from './NotificationCandidate';
import { NotificationCategory } from './NotificationCategory';

const activeKey = (candidate: NotificationCandidate) => candidate.subjectKey ?? candidate.key;

/** Start from the first successful snapshot without announcing what was already active. */
export const useNewNotificationCandidates = (category: NotificationCategory, candidates: NotificationCandidate[] | undefined) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const previousKeys = useRef<Set<string> | undefined>(undefined);
    useEffect(() => {
        if (!candidates) return;
        const previous = previousKeys.current;
        previousKeys.current = new Set(candidates.map(activeKey));
        if (previous) announce?.(category, candidates.filter(candidate => !previous.has(activeKey(candidate))));
    }, [candidates, category, announce]);
};
