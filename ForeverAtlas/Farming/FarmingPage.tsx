// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { AddonSessionImportPanel } from './Sessions/ImportingAddon/AddonSessionImportPanel';
import { ActiveSessionPanel } from './Sessions/Journal/ActiveSessionPanel';
import { SessionList } from './Sessions/Journal/SessionList';
import { LogSessionForm } from './Sessions/Logging/LogSessionForm';
import { LoadSampleSessions } from './Sessions/Sampling/LoadSampleSessions';
import { RouteRanking } from './Routes/Ranking/RouteRanking';
import { GatherMateImport } from './GatherMate/Importing/GatherMateImport';
import { GatherMateRanking } from './GatherMate/Density/GatherMateRanking';
import { SessionsInWorkspace } from './Sessions/Journal/Journal';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from './useCharacterNames';

const FarmingLab = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const [sessions] = SessionsInWorkspace.use({ workspaceId: workspaceId as never });
    const characters = useCharacterNames(workspaceId);
    const names = useItemNames(isDemo ? undefined : Guid.parse(workspaceId));

    return (
        <>
            <Alert severity='info'>
                Realized gold is coin, sales and costs you recorded. Unsold loot estimates use a synthetic reference price table
                and are shown separately. Imported addon bag gains are unpriced. Routes and their benchmarks are synthetic placeholders.
            </Alert>
            <AddonSessionImportPanel
                workspaceId={workspaceId}
                isDemo={isDemo}
                names={names}
                journalSessionIds={new Set(sessions.data.map(session => session.id.toString()))}
            />
            <QueryState isPerforming={sessions.isPerforming} hasData={sessions.hasData} isAuthorized={sessions.isAuthorized} isSuccess={sessions.isSuccess}>
                {sessions.data.length === 0 && <LoadSampleSessions workspaceId={workspaceId} characterId={characters.options[0]?.id} />}
                <ActiveSessionPanel workspaceId={workspaceId} sessions={sessions.data} characters={characters} />
                <LogSessionForm workspaceId={workspaceId} characters={characters} />
                <SessionList sessions={sessions.data} characters={characters} names={names} />
            </QueryState>
            <RouteRanking workspaceId={workspaceId} />
            <GatherMateImport workspaceId={workspaceId} isDemo={isDemo} />
            <GatherMateRanking workspaceId={workspaceId} />
        </>
    );
};

export const FarmingPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Farming</Typography>
            {selected && <Box><Button component={Link} variant='outlined' to={`/farming/loot-log?workspace=${selected.id}`}>Loot log</Button></Box>}
            {selected
                ? <FarmingLab key={selected.id.toString()} workspaceId={selected.id.toString()} isDemo={selected.isDemo} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
