// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SavedPlan } from '../Listing/Listing';
import { PreviewSavedPlan } from '../Previewing/Previewing';
import { RecomputeProductionPlan } from './Recomputing';
import { SnapshotDiff } from './SnapshotDiff';
import { workshopText } from '../../workshopText';

const ReplacementPreview = ({ saved }: { saved: SavedPlan }) => {
    const { recompute: text } = useTranslation(workshopText);
    const [result] = PreviewSavedPlan.use({ workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision });
    const [replace] = RecomputeProductionPlan.use();
    const runner = useCommandRunner(text.failure);
    const preview = result.data[0];

    const apply = async () => {
        if (!preview || runner.busy || runner.succeeded || result.isPerforming) return;
        await runner.run(() => {
            replace.workspaceId = saved.workspaceId;
            replace.planId = saved.id;
            replace.revision = saved.revision;
            replace.fingerprint = preview.fingerprint;
            return replace.execute();
        });
    };

    return <QueryState {...result} isEmpty={result.hasData && !preview} emptyMessage={text.noPreview}>
        {preview && (preview.fingerprint === saved.fingerprint && !saved.isRestored
            ? <Typography>{text.noChanges}</Typography>
            : <>
                <Alert severity='warning' variant='outlined'>{preview.fingerprint === saved.fingerprint ? text.confirmRestored : text.replaceWarning}</Alert>
                <SnapshotDiff previous={saved.snapshot} next={preview.snapshot} />
                <Box><Button variant='contained' disabled={result.isPerforming || runner.busy || runner.succeeded} onClick={() => { void apply(); }}>{text.replace}</Button></Box>
                {runner.succeeded && <Typography role='status'>{text.accepted}</Typography>}
            </>)}
        {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
    </QueryState>;
};

export const RecomputePlanPanel = ({ saved }: { saved: SavedPlan }) => {
    const { recompute: text } = useTranslation(workshopText);
    const [request, setRequest] = useState(0);
    return <Panel title={text.title} aside={<Button variant='outlined' onClick={() => setRequest(version => version + 1)}>{request ? text.refresh : text.preview}</Button>}>
        <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
        {request > 0 && <ReplacementPreview key={request} saved={saved} />}
    </Panel>;
};
