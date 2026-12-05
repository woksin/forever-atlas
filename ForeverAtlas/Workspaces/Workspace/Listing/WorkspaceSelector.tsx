// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { MenuItem, Select, Typography } from '@mui/material';
import { CreateWorkspace } from '../Creation/Creation';
import { useSelectedWorkspace } from './useSelectedWorkspace';

/** Workspace picker; creates "Local workspace" once when none exists. */
export const WorkspaceSelector = () => {
    const { workspaces, selected, select, isLoading, isFailed } = useSelectedWorkspace();
    const [createWorkspace] = CreateWorkspace.use();
    const requested = useRef(false);

    useEffect(() => {
        if (isLoading || isFailed || workspaces.length > 0 || requested.current) return;
        requested.current = true;
        createWorkspace.name = 'Local workspace';
        createWorkspace.execute();
    }, [isLoading, isFailed, workspaces.length, createWorkspace]);

    if (isFailed) return <Typography component='span' sx={{ fontSize: 13 }} color='error'>Workspaces unavailable</Typography>;
    if (!selected) return <Typography component='span' sx={{ fontSize: 13 }} color='text.secondary'>{isLoading ? 'Loading…' : 'Creating workspace…'}</Typography>;

    return (
        <Select size='small' value={selected.id.toString()} onChange={event => select(event.target.value)} inputProps={{ 'aria-label': 'Workspace' }} sx={{ fontSize: 13, minWidth: { xs: 0, sm: 160 } }}>
            {workspaces.map(workspace => <MenuItem key={workspace.id.toString()} value={workspace.id.toString()}>{workspace.name}</MenuItem>)}
        </Select>
    );
};
