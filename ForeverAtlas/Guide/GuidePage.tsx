// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { AccessibilityContext } from '../Design/AccessibilityContext';
import { atlasTypography } from '../Design/tokens';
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
import './GuidePage.css';

export const GuidePage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page } = useTranslation(guideText);
    const textScale = useContext(AccessibilityContext)?.resolved.textScale ?? 1;
    return <div className='guide-page'>
        <h1 className='guide-page__heading' style={{ fontSize: atlasTypography.heading * textScale }}>{page.title}</h1>
        {selected ? <div className='guide-page__panels' key={selected.id.toString()}>
            {/* Components Message announces info politely; the wrapper keeps the assertive alert role. */}
            <div role='alert'><Message severity='info' live={false} text={<>{selected.isDemo && page.demoPrefix}{page.goalsNotice}</>} /></div>
            <GoalProgress workspaceId={selected.id} />
            <CollectionProgressPanel key={selected.id.toString()} workspaceId={selected.id} />
            <MountEvidence workspaceId={selected.id} />
            {!selected.isDemo && <AllTheThingsCollections key={selected.id.toString()} workspaceId={selected.id} />}
            <CollectionCoverage workspaceId={selected.id} />
            <CollectionGoalForm workspaceId={selected.id} />
            <OpportunityPlan workspaceId={selected.id} />
            <MultiDaySchedule workspaceId={selected.id} />
        </div> : <p>{isLoading ? page.loadingWorkspaces : isFailed ? page.workspacesFailed : page.chooseWorkspace}</p>}
    </div>;
};
