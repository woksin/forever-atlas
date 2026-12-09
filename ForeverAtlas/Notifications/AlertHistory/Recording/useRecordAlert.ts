// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import type { NotificationCategory } from '../../NotificationCategory';
import { AlertRecorder, type RecordAlertCommand } from './AlertRecorder';
import { RecordAlertFired } from './Recording';

export const useRecordAlert = () => {
    const [command] = RecordAlertFired.use();
    const [failedWorkspaces, setFailedWorkspaces] = useState<ReadonlySet<string>>(() => new Set());
    const recorder = useMemo(() => {
        // The recorder writes a NotificationCategory; the generated proxy accepts any string.
        const writable: RecordAlertCommand = {
            set workspaceId(value: Guid) { command.workspaceId = value; },
            set key(value: string) { command.key = value; },
            set kind(value: NotificationCategory) { command.kind = value; },
            set title(value: string) { command.title = value; },
            set detail(value: string) { command.detail = value; },
            set characterId(value: Guid | undefined) { command.characterId = value; },
            set firedAt(value: Date) { command.firedAt = value; },
            execute: command.execute.bind(command),
        };
        return new AlertRecorder(writable, workspace => setFailedWorkspaces(previous => new Set(previous).add(workspace)));
    }, [command]);
    const record = useMemo(() => recorder.record.bind(recorder), [recorder]);

    return { record, failedWorkspaces };
};
