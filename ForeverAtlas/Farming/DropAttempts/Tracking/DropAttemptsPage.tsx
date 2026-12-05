// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Link } from 'react-router-dom';
import { TargetsDownload } from '../../../Addon/Targets/TargetsDownload';
import { DropAttemptsInWorkspace } from './Tracking';
import { DropTargetCard } from './DropTargetCard';
import { DefineDropTargetForm } from '../Defining/DefineDropTargetForm';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useCharacterNames } from '../../useCharacterNames';
import { farmingText } from '../../farmingText';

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
            <QueryState {...result} isEmpty={targets.length === 0} emptyMessage={dropPage.empty}>
                {targets.map(target => <DropTargetCard key={target.id.toString()} target={target} characters={characters} />)}
            </QueryState>
        </>
    );
};

export const DropAttemptsPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { common, dropPage } = useTranslation(farmingText);
    return (
        <Stack component='section' spacing={2}>
            <Box><Button component={Link} to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>{dropPage.back}</Button></Box>
            <Typography variant='h1' component='h1'>{dropPage.title}</Typography>
            <Typography color='text.secondary'>
                {dropPage.intro}
            </Typography>
            <Alert severity='info'>
                {dropPage.onlyRecorded}
            </Alert>
            {isFailed ? <Alert severity='error'>{dropPage.workspacesFailed}</Alert> : selected
                ? <WorkspaceTargets key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? common.loading : dropPage.chooseWorkspace}</Typography>}
        </Stack>
    );
};
