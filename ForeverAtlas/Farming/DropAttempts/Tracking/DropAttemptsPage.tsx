// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { TargetsDownload } from '../../../Addon/Targets/TargetsDownload';
import { DropAttemptsInWorkspace } from './Tracking';
import { DropTargetCard } from './DropTargetCard';
import { DefineDropTargetForm } from '../Defining/DefineDropTargetForm';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useCharacterNames } from '../../useCharacterNames';
import { farmingText } from '../../farmingText';
import './DropAttemptsPage.css';

const WorkspaceTargets = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = DropAttemptsInWorkspace.use({ workspaceId });
    const { dropPage } = useTranslation(farmingText);
    const characters = useCharacterNames(workspaceId.toString());
    const board = result.data[0];
    const targets = board?.targets ?? [];
    return (
        <>
            <DefineDropTargetForm workspaceId={workspaceId} observedInstances={board?.observedInstances ?? []} />
            <TargetsDownload workspaceId={workspaceId} />
            <QueryState {...result} hasData={result.hasData} isEmpty={targets.length === 0} emptyMessage={dropPage.empty}>
                {targets.map(target => <DropTargetCard key={target.id.toString()} target={target} characters={characters} />)}
            </QueryState>
        </>
    );
};

export const DropAttemptsPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { common, dropPage } = useTranslation(farmingText);
    return (
        <section className='drop-attempts-page'>
            <div><AtlasLinkButton variant='ghost' to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>{dropPage.back}</AtlasLinkButton></div>
            <h1 className='drop-attempts-page__title'>{dropPage.title}</h1>
            <p className='drop-attempts-page__note'>
                {dropPage.intro}
            </p>
            <div role='alert'><Message severity='info' text={dropPage.onlyRecorded} live={false} /></div>
            {isFailed ? <Message severity='error' text={dropPage.workspacesFailed} /> : selected
                ? <WorkspaceTargets key={selected.id.toString()} workspaceId={selected.id} />
                : <p className='drop-attempts-page__note'>{isLoading ? common.loading : dropPage.chooseWorkspace}</p>}
        </section>
    );
};
