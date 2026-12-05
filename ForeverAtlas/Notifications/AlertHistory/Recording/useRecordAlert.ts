// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useRef, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { NotificationCandidate } from '../../NotificationCandidate';
import { NotificationCategory } from '../../NotificationCategory';
import { RecordAlertFired } from './Recording';

export const useRecordAlert = () => {
    const [command] = RecordAlertFired.use();
    const pending = useRef(Promise.resolve());
    const [failedWorkspaces, setFailedWorkspaces] = useState<ReadonlySet<string>>(() => new Set());

    const record = useCallback((workspaceId: Guid, kind: NotificationCategory, candidate: NotificationCandidate, firedAt: Date) => {
        // Reuse one proxy without overlapping its mutable inputs or competing for the workspace index within this tab.
        pending.current = pending.current.then(async () => {
            try {
                command.workspaceId = workspaceId;
                command.key = candidate.key;
                command.kind = kind;
                command.title = candidate.title;
                command.detail = candidate.body;
                command.characterId = candidate.characterId ? Guid.parse(candidate.characterId) : undefined;
                command.firedAt = firedAt;

                const result = await command.execute();
                if (result.isSuccess) return;
                // Another tab may have recorded this occurrence or updated the workspace. Re-decide once on fresh state.
                if (result.validationResults.some(finding => finding.reason === 'concurrencyViolation') && (await command.execute()).isSuccess) return;
            } catch {
                // The browser notification already fired. Report an incomplete history rather than delivering it again.
            }
            setFailedWorkspaces(previous => new Set(previous).add(workspaceId.toString()));
        });
    }, [command]);

    return { record, failedWorkspaces };
};
