// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Stack, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CollectionCoverage } from '../Collections/Catalog/Coverage/CollectionCoverage';
import { CollectionProgressPanel } from '../Collections/Tracking/Progress/CollectionProgressPanel';
import { CollectionGoalForm } from '../Collections/Goals/Setting/CollectionGoalForm';
import { AllTheThingsCollections } from '../Collections/Observations/AllTheThings/AllTheThingsCollections';
import { MountEvidence } from '../Collections/Mounts/Evidence/MountEvidence';
import { GoalProgress } from '../Collections/Goals/Progress/GoalProgress';
import { MultiDaySchedule } from '../Goals/Opportunities/Planning/MultiDaySchedule';
import { OpportunityPlan } from '../Goals/Opportunities/Planning/OpportunityPlan';
import { guideText } from './guideText';

export const GuidePage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page } = useTranslation(guideText);
    return <Stack spacing={2}>
        <Typography variant='h1' component='h1'>{page.title}</Typography>
        {selected ? <Stack spacing={3} key={selected.id.toString()}>
            <Alert severity='info'>{selected.isDemo && page.demoPrefix}{page.goalsNotice}</Alert>
            <GoalProgress workspaceId={selected.id} />
            <CollectionProgressPanel key={selected.id.toString()} workspaceId={selected.id} />
            <MountEvidence workspaceId={selected.id} />
            {!selected.isDemo && <AllTheThingsCollections key={selected.id.toString()} workspaceId={selected.id} />}
            <CollectionCoverage workspaceId={selected.id} />
            <CollectionGoalForm workspaceId={selected.id} />
            <OpportunityPlan workspaceId={selected.id} />
            <MultiDaySchedule workspaceId={selected.id} />
        </Stack> : <Typography>{isLoading ? page.loadingWorkspaces : isFailed ? page.workspacesFailed : page.chooseWorkspace}</Typography>}
    </Stack>;
};
