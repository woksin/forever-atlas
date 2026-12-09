// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Workspace } from '../../Workspaces/Workspace/Listing/Listing';
import { SetupChecklist } from '../Checklist/SetupChecklist';
import { GoalPreset } from './GoalPreset';
import { GoalPresetPicker } from './GoalPresetPicker';
import { GoalPresetSteps } from './GoalPresetSteps';
import { goalPresetText } from './goalPresetText';
import './GoalSetup.css';

const storageKey = (workspace: Workspace) => `forever-atlas.setup-checklist.goal.${workspace.id}`;

const loadGoal = (workspace: Workspace) => {
    try {
        const stored = localStorage.getItem(storageKey(workspace));
        return Object.values(GoalPreset).find(goal => goal === stored);
    } catch {
        return undefined;
    }
};

const rememberGoal = (workspace: Workspace, goal: GoalPreset): boolean => {
    try {
        localStorage.setItem(storageKey(workspace), goal);
        return true;
    } catch {
        return false;
    }
};

const WorkspaceGoalSetup = ({ workspace, onboarding }: { workspace: Workspace; onboarding: boolean }) => {
    const text = useTranslation(goalPresetText);
    const [applied, setApplied] = useState(() => loadGoal(workspace));
    const [open, setOpen] = useState(onboarding);
    const [notice, setNotice] = useState<{ stored: boolean }>();

    const record = (goal: GoalPreset) => {
        setApplied(goal);
        setNotice({ stored: rememberGoal(workspace, goal) });
        setOpen(false);
    };

    return (
        <div className='goal-setup'>
            {open
                ? <GoalPresetPicker workspaceId={workspace.id} workspaceName={String(workspace.name)} applied={applied} onApplied={record} onClose={() => setOpen(false)} />
                : <div><Button variant='outline' onClick={() => { setNotice(undefined); setOpen(true); }}>{applied ? text.change : text.open}</Button></div>}
            {notice && (
                <div role='alert'>
                    <Message className='goal-setup__notice' severity={notice.stored ? 'success' : 'warn'} live={false} text={notice.stored ? text.applied : text.checklistStorageFailure} />
                </div>
            )}
            <SetupChecklist workspaceId={workspace.id.toString()} prioritySteps={applied && <GoalPresetSteps goal={applied} />} />
        </div>
    );
};

/** The optional Today preset and its companion setup checklist, scoped to the selected workspace. */
export const GoalSetup = ({ workspace, onboarding = false }: { workspace?: Workspace; onboarding?: boolean }) => {
    const text = useTranslation(goalPresetText);
    if (workspace) return <WorkspaceGoalSetup key={workspace.id.toString()} workspace={workspace} onboarding={onboarding} />;
    return <div className='goal-setup'>
        <p className='goal-setup__secondary'>{text.noWorkspace}</p>
        <SetupChecklist />
    </div>;
};
