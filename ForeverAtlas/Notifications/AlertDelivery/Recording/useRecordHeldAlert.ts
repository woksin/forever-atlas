// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { HeldAlertRecorder } from './HeldAlertRecorder';
import { RecordAlertHeldBack } from './Recording';

export const useRecordHeldAlert = () => {
    const [command] = RecordAlertHeldBack.use();
    const [failedWorkspaces, setFailedWorkspaces] = useState<ReadonlySet<string>>(() => new Set());
    const recorder = useMemo(() => new HeldAlertRecorder(command,
        workspace => setFailedWorkspaces(previous => new Set(previous).add(workspace))), [command]);
    const record = useMemo(() => recorder.record.bind(recorder), [recorder]);
    return { record, failedWorkspaces };
};
