// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { Alert, Box, Button, Typography } from '@mui/material';
import { EmptyState } from '../Design/EmptyState';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { placeNotesLink } from './Places/attachmentLinks';
import { placeNotesText } from './Places/placeNotesText';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { AddonSessionImportPanel } from './Sessions/ImportingAddon/AddonSessionImportPanel';
import { ActiveSessionPanel } from './Sessions/Journal/ActiveSessionPanel';
import { SessionList } from './Sessions/Journal/SessionList';
import { LogSessionForm } from './Sessions/Logging/LogSessionForm';
import { LoadSampleSessions } from './Sessions/Sampling/LoadSampleSessions';
import { GatheringNodePanel } from './Gathering/Observing/GatheringNodePanel';
import { AuthoredFarmRoutesPanel } from './Routes/ListingAuthored/AuthoredFarmRoutesPanel';
import { RouteRanking } from './Routes/Ranking/RouteRanking';
import { GatherMateImport } from './GatherMate/Importing/GatherMateImport';
import { GatherMateRanking } from './GatherMate/Density/GatherMateRanking';
import { GatherMateWaypointExport } from './GatherMate/Waypoints/GatherMateWaypointExport';
import { SessionsInWorkspace } from './Sessions/Journal/Journal';
import { QueryState } from '../Design/QueryState';
import { Metric, Money } from '../Design/Planning';
import { FarmVendorFloorsInWorkspace } from './Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from './Pricing/VendorFloors/LootVendorMinimumNote';
import { useCharacterNames } from './useCharacterNames';
import { farmingText } from './farmingText';
import { useBuildMarkers } from '../Accounts/Import/BuildMarkers/useBuildMarkers';
import { farmSessionsCsvHref } from '../Economy/Reporting/Exporting/accountingCsvDownloads';

const FarmingLab = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const [sessions] = SessionsInWorkspace.use({ workspaceId: workspaceId as never });
    const [floors] = FarmVendorFloorsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const minimum = floors.data?.account;
    const characters = useCharacterNames(workspaceId);
    const names = useItemNames(isDemo ? undefined : Guid.parse(workspaceId));
    const { page } = useTranslation(farmingText);
    const markers = useBuildMarkers(isDemo ? undefined : Guid.parse(workspaceId));

    return (
        <>
            <Alert severity='info'>
                {page.caveat}
            </Alert>
            <QueryState {...floors}>
                {minimum && <Box>
                    <Metric label={page.vendorFloorMetric} value={<Money copper={minimum.totalCopper} />} />
                    <Typography variant='caption' color='text.secondary'><LootVendorMinimumNote minimum={minimum} /></Typography>
                </Box>}
            </QueryState>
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
                <ExportNotice audience={ExportAudience.Private} />
                <Box><Button href={farmSessionsCsvHref(workspaceId)} size='small' variant='outlined'>{page.downloadSessionsCsv}</Button></Box>
                <SessionList sessions={sessions.data} characters={characters} names={names} floors={floors.data?.sessions} markers={markers} />
            </QueryState>
            {!isDemo && <AuthoredFarmRoutesPanel workspaceId={Guid.parse(workspaceId)} sessions={sessions.data} characters={characters} />}
            <RouteRanking workspaceId={workspaceId} markers={markers} />
            {!isDemo && <GatheringNodePanel workspaceId={Guid.parse(workspaceId)} />}
            <GatherMateImport workspaceId={workspaceId} isDemo={isDemo} />
            <GatherMateRanking workspaceId={workspaceId} />
            {!isDemo && <GatherMateWaypointExport workspaceId={workspaceId} />}
        </>
    );
};

export const FarmingPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const { common, page } = useTranslation(farmingText);
    const places = useTranslation(placeNotesText);
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {selected && <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button component={Link} variant='outlined' to={placeNotesLink(selected.id.toString())}>{places.title}</Button>
                <Button component={Link} variant='outlined' to={`/farming/loot-log?workspace=${selected.id}`}>{page.lootLog}</Button>
                <Button component={Link} variant='outlined' to={`/farming/drop-attempts?workspace=${selected.id}`}>{page.dropAttempts}</Button>
            </Box>}
            {selected
                ? <FarmingLab key={selected.id.toString()} workspaceId={selected.id.toString()} isDemo={selected.isDemo} />
                : isLoading ? <Typography color='text.secondary'>{common.loading}</Typography> : <EmptyState reason='noImport' section='farming' message={page.noWorkspace} />}
        </Box>
    );
};
