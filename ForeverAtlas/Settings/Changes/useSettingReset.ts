// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import type { SettingChange, SettingChangeGroup } from './settingChanges';

interface ResetState {
    group: string;
    row: string;
    name: string;
    phase: 'sending' | 'waiting' | 'done' | 'failed';
}

export const useSettingReset = (groups: SettingChangeGroup[]) => {
    const [reset, setReset] = useState<ResetState>();
    const group = groups.find(candidate => candidate.id === reset?.group);
    const rowStillChanged = !!group?.rows.some(row => row.id === reset?.row);
    const confirmed = !!group && (!group.status || group.status === 'ready') && !rowStillChanged;
    const busy = reset?.phase === 'sending' || reset?.phase === 'waiting';

    // A successful command can precede its read model update. Don't use the old
    // snapshot to issue another reset (some commands replace an entire policy).
    useEffect(() => {
        if (reset?.phase !== 'waiting') return;
        if (confirmed) {
            setReset({ ...reset, phase: 'done' });
            return;
        }
        const timeout = window.setTimeout(() => setReset({ ...reset, phase: 'failed' }), 5000);
        return () => window.clearTimeout(timeout);
    }, [reset, confirmed]);

    const restore = async (groupId: string, row: SettingChange) => {
        if (busy) return;
        const attempt: ResetState = { group: groupId, row: row.id, name: row.name, phase: 'sending' };
        setReset(attempt);
        try {
            const result = await row.reset();
            setReset({ ...attempt, phase: !result || result.isSuccess ? 'waiting' : 'failed' });
        } catch {
            setReset({ ...attempt, phase: 'failed' });
        }
    };
    return { reset, busy, restore };
};
