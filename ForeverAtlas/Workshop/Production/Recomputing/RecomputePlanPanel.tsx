// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SavedPlan } from '../Listing/Listing';
import { PreviewSavedPlan } from '../Previewing/Previewing';
import { RecomputeProductionPlan } from './Recomputing';
import { RecomputePlanPanelViewModel } from './RecomputePlanPanelViewModel';
import { SnapshotDiff } from './SnapshotDiff';
import { workshopText } from '../../workshopText';
import '../../workshop.css';

const ReplacementPreview = withViewModel<RecomputePlanPanelViewModel, { saved: SavedPlan }>(
    RecomputePlanPanelViewModel, ({ viewModel: runner, props: { saved } }) => {
        const { recompute: text } = useTranslation(workshopText);
        const [result] = PreviewSavedPlan.use({ workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision });
        const [replace, setReplace] = RecomputeProductionPlan.use();
        const preview = result.data[0];
        const matchesSavedFingerprint = preview && preview.fingerprint === saved.fingerprint;
        const applyDisabled = !runner.canApply(result.isPerforming);
        const replacement = preview && { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision, fingerprint: preview.fingerprint };

        return <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !preview} emptyMessage={text.noPreview}>
            {preview && (matchesSavedFingerprint && !saved.isRestored
                ? <p className='workshop-text'>{text.noChanges}</p>
                : <>
                    <div role='alert'><Message severity='warn' text={matchesSavedFingerprint ? text.confirmRestored : text.replaceWarning} live={false} /></div>
                    <SnapshotDiff previous={saved.snapshot} next={preview.snapshot} />
                    <div><Button type='button' variant='solid' disabled={applyDisabled}
                        onClick={() => { void runner.apply(result.isPerforming, replacement, replace, setReplace, text.failure); }}>{text.replace}</Button></div>
                    {runner.command.succeeded && <p className='workshop-text' role='status'>{text.accepted}</p>}
                </>)}
            {runner.command.errors.length > 0 && <Message severity='error' text={runner.command.errors.join(' ')} />}
        </QueryState>;
    });

export const RecomputePlanPanel = ({ saved }: { saved: SavedPlan }) => {
    const { recompute: text } = useTranslation(workshopText);
    const [request, setRequest] = useState(0);
    return <Panel title={text.title} aside={<Button type='button' variant='outline' onClick={() => setRequest(version => version + 1)}>{request ? text.refresh : text.preview}</Button>}>
        <p className='workshop-text workshop-text--secondary'>{text.intro}</p>
        {request > 0 && <ReplacementPreview key={request} saved={saved} />}
    </Panel>;
};
