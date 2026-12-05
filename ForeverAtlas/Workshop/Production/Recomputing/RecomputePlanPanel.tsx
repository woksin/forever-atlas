// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SavedPlan } from '../Listing/Listing';
import { PreviewSavedPlan } from '../Previewing/Previewing';
import { RecomputeProductionPlan } from './Recomputing';
import { SnapshotDiff } from './SnapshotDiff';

const ReplacementPreview = ({ saved }: { saved: SavedPlan }) => {
    const [result] = PreviewSavedPlan.use({ workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision });
    const [replace] = RecomputeProductionPlan.use();
    const runner = useCommandRunner('The saved snapshot could not be replaced.');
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

    return <QueryState {...result} isEmpty={result.hasData && !preview} emptyMessage='No preview for this saved revision. Try again.'>
        {preview && (preview.fingerprint === saved.fingerprint
            ? <Typography>No changes from the saved snapshot.</Typography>
            : <>
                <Alert severity='warning' variant='outlined'>Replacing the saved snapshot clears all manual checks. Nothing changes until you apply this preview.</Alert>
                <SnapshotDiff previous={saved.snapshot} next={preview.snapshot} />
                <Box><Button variant='contained' disabled={result.isPerforming || runner.busy || runner.succeeded} onClick={() => { void apply(); }}>Replace with this preview</Button></Box>
                {runner.succeeded && <Typography role='status'>Replacement accepted. Loading the saved revision…</Typography>}
            </>)}
        {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
    </QueryState>;
};

export const RecomputePlanPanel = ({ saved }: { saved: SavedPlan }) => {
    const [request, setRequest] = useState(0);
    return <Panel title='Recompute' aside={<Button variant='outlined' onClick={() => setRequest(version => version + 1)}>{request ? 'Refresh preview' : 'Preview recompute'}</Button>}>
        <Typography variant='body2' color='text.secondary'>Compare the saved plan with a new estimate using the same settings and current observations.</Typography>
        {request > 0 && <ReplacementPreview key={request} saved={saved} />}
    </Panel>;
};
