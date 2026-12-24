// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Dropdown } from '@cratis/components/Dropdown';
import { workspacesText } from '../../workspacesText';
import { CreateWorkspace } from '../Creation/Creation';
import { useSelectedWorkspace } from './useSelectedWorkspace';
import { WorkspaceSelectorViewModel } from './WorkspaceSelectorViewModel';
import './WorkspaceSelector.css';

/** Workspace picker; creates "Local workspace" once when none exists. */
export const WorkspaceSelector = withViewModel<WorkspaceSelectorViewModel>(WorkspaceSelectorViewModel, ({ viewModel: selector }) => {
    const { selector: text } = useTranslation(workspacesText);
    const { workspaces, selected, isLost, select, isLoading, isFailed } = useSelectedWorkspace();
    const [createWorkspace] = CreateWorkspace.use();

    useEffect(() => {
        selector.createDefaultWhenEmpty(workspaces.length, isLoading, isFailed, createWorkspace);
    }, [isLoading, isFailed, workspaces.length, createWorkspace, selector]);

    if (isFailed) return <span className='workspace-selector__status workspace-selector__status--error'>{text.unavailable}</span>;
    if (!selected) return <span className='workspace-selector__status'>{isLoading ? text.loading : text.creating}</span>;

    return (
        <>
            <Dropdown<string> className='workspace-selector' value={selected.id.toString()} onChange={select} aria-label={text.ariaLabel}
                options={workspaces.map(workspace => ({ value: workspace.id.toString(), label: workspace.name }))} optionLabel='label' optionValue='value' />
            {isLost && <span role='status' className='workspace-selector__status workspace-selector__status--lost'>{text.linkedGone}</span>}
        </>
    );
});
