// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { Link } from 'react-router-dom';
import { TargetsDownload } from '../../../Addon/Targets/TargetsDownload';
import { DropAttemptsInWorkspace } from './Tracking';
import { DropTargetCard } from './DropTargetCard';
import { DefineDropTargetForm } from '../Defining/DefineDropTargetForm';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useCharacterNames } from '../../useCharacterNames';

const WorkspaceTargets = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = DropAttemptsInWorkspace.use({ workspaceId });
    const characters = useCharacterNames(workspaceId.toString());
    const board = result.data[0];
    const targets = board?.targets ?? [];
    return (
        <>
            <DefineDropTargetForm workspaceId={workspaceId} observedInstances={board?.observedInstances ?? []} />
            <TargetsDownload workspaceId={workspaceId} />
            <QueryState {...result} isEmpty={targets.length === 0} emptyMessage='No drop targets yet. Add an item you are hunting above.'>
                {targets.map(target => <DropTargetCard key={target.id.toString()} target={target} characters={characters} />)}
            </QueryState>
        </>
    );
};

export const DropAttemptsPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack component='section' spacing={2}>
            <Box><Button component={Link} to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>Back to Farming</Button></Box>
            <Typography variant='h1' component='h1'>Drop attempts</Typography>
            <Typography color='text.secondary'>
                Counts your own attempts at items you are hunting, from your imported instance entries, farm sessions, loot log and what you add by hand.
                Atlas has no drop rates: a probability appears only from an estimate you enter, and is labelled as yours.
            </Typography>
            <Alert severity='info'>
                Only recorded attempts are counted. Runs made before the addon or a tracker recorded them, kills without a loot window and
                entries whose instance name was not captured are not included; add those by hand.
            </Alert>
            {isFailed ? <Alert severity='error'>Workspaces could not be loaded.</Alert> : selected
                ? <WorkspaceTargets key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'Choose a workspace to track drop attempts.'}</Typography>}
        </Stack>
    );
};
