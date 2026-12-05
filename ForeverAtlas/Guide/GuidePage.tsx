// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Stack, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CollectionCoverage } from '../Collections/Catalog/Coverage/CollectionCoverage';
import { CollectionGoalForm } from '../Collections/Goals/Setting/CollectionGoalForm';
import { AllTheThingsCollections } from '../Collections/Observations/AllTheThings/AllTheThingsCollections';
import { MountEvidence } from '../Collections/Mounts/Evidence/MountEvidence';
import { GoalProgress } from '../Collections/Goals/Progress/GoalProgress';
import { MultiDaySchedule } from '../Goals/Opportunities/Planning/MultiDaySchedule';
import { OpportunityPlan } from '../Goals/Opportunities/Planning/OpportunityPlan';

export const GuidePage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <Stack spacing={2}>
        <Typography variant='h1' component='h1'>Guide</Typography>
        {selected ? <Stack spacing={3} key={selected.id.toString()}>
            <Alert severity='info'>{selected.isDemo && 'Demo workspace. '}These goals belong to this workspace. Goal IDs have no verified mapping to mount journal IDs. Matching numbers, including fixture IDs, do not confirm or contradict manual progress.</Alert>
            <GoalProgress workspaceId={selected.id} />
            <MountEvidence workspaceId={selected.id} />
            {!selected.isDemo && <AllTheThingsCollections key={selected.id.toString()} workspaceId={selected.id} />}
            <CollectionCoverage workspaceId={selected.id} />
            <CollectionGoalForm workspaceId={selected.id} />
            <OpportunityPlan workspaceId={selected.id} />
            <MultiDaySchedule workspaceId={selected.id} />
        </Stack> : <Typography>{isLoading ? 'Loading workspaces…' : isFailed ? 'Workspaces could not be loaded.' : 'Choose or create a workspace to track goals.'}</Typography>}
    </Stack>;
};
