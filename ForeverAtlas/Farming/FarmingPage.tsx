// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { Message } from '@cratis/components/Display';
import { EmptyState } from '../Design/EmptyState';
import { AtlasLinkButton } from '../Design/AtlasLink';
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
import { RouteHeadline } from './Routes/Ranking/RouteHeadline';
import { RouteRanking } from './Routes/Ranking/RouteRanking';
import { GatherMateImport } from './GatherMate/Importing/GatherMateImport';
import { GatherMateRanking } from './GatherMate/Density/GatherMateRanking';
import { GatherMateWaypointExport } from './GatherMate/Waypoints/GatherMateWaypointExport';
import { SessionsInWorkspace } from './Sessions/Journal/Journal';
import { FoldedSection } from '../Design/FoldedSection';
import { useScrollToAnchor } from '../Design/useScrollToAnchor';
import { QueryState } from '../Design/QueryState';
import { Metric, Money } from '../Design/Planning';
import { FarmVendorFloorsInWorkspace } from './Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from './Pricing/VendorFloors/LootVendorMinimumNote';
import { useCharacterNames } from './useCharacterNames';
import { farmingText } from './farmingText';
import { farmOrBuyText } from './FarmOrBuy/farmOrBuyText';
import { useBuildMarkers } from '../Accounts/Import/BuildMarkers/useBuildMarkers';
import { farmSessionsCsvHref } from '../Economy/Reporting/Exporting/accountingCsvDownloads';
import './FarmingPage.css';

const FarmingLab = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const [sessions] = SessionsInWorkspace.use({ workspaceId: workspaceId as never });
    const [floors] = FarmVendorFloorsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const minimum = floors.data?.account;
    const [floorChoice, setFloorChoice] = useState<boolean>();
    const floorProblem = !floors.isAuthorized || (floors.isReady && !floors.isPerforming && !floors.isSuccess);
    const characters = useCharacterNames(workspaceId);
    const [characterId, setCharacterId] = useState('');
    const routeCharacter = characters.options.find(option => option.id === characterId);
    const names = useItemNames(isDemo ? undefined : Guid.parse(workspaceId));
    const { page } = useTranslation(farmingText);
    const markers = useBuildMarkers(isDemo ? undefined : Guid.parse(workspaceId));

    return (
        <>
            <RouteHeadline workspaceId={workspaceId} isDemo={isDemo} characters={characters.options}
                character={routeCharacter} onSelectCharacter={setCharacterId} />
            <QueryState isReady={sessions.isReady} isPerforming={sessions.isPerforming} hasData={sessions.hasData} isAuthorized={sessions.isAuthorized} isSuccess={sessions.isSuccess}>
                <ActiveSessionPanel workspaceId={workspaceId} sessions={sessions.data} characters={characters} />
                <SessionList sessions={sessions.data} characters={characters} names={names} floors={floors.data?.sessions} markers={markers}
                    actions={<>
                        <ExportNotice audience={ExportAudience.Private} />
                        <div><AtlasLinkButton href={farmSessionsCsvHref(workspaceId)} size='small' variant='outline'>{page.downloadSessionsCsv}</AtlasLinkButton></div>
                        {sessions.data.length === 0 && <LoadSampleSessions workspaceId={workspaceId} characterId={characters.options[0]?.id} />}
                    </>} />
            </QueryState>
            <RouteRanking workspaceId={workspaceId} markers={markers} />
            <div role='alert'><Message severity='info' text={page.caveat} live={false} /></div>
            {minimum?.totalCopper != null ? <QueryState {...floors} hasData={floors.hasData}>
                <div>
                    <Metric label={page.vendorFloorMetric} value={<Money copper={minimum.totalCopper} />} />
                    <span className='farming-page__caption'><LootVendorMinimumNote minimum={minimum} /></span>
                </div>
            </QueryState> : <FoldedSection title={page.vendorFloorMetric} level='h2' choice={floorChoice} onChoose={setFloorChoice}
                sign={floorProblem ? 'problem' : undefined}>
                <QueryState {...floors} hasData={floors.hasData}>
                    <Money copper={minimum?.totalCopper} />
                    {minimum && <span className='farming-page__caption'><LootVendorMinimumNote minimum={minimum} /></span>}
                </QueryState>
            </FoldedSection>}
            <AddonSessionImportPanel workspaceId={workspaceId} isDemo={isDemo} names={names}
                journalSessionIds={new Set(sessions.data.map(session => session.id.toString()))} />
            <LogSessionForm workspaceId={workspaceId} characters={characters} />
            {!isDemo && <AuthoredFarmRoutesPanel workspaceId={Guid.parse(workspaceId)} sessions={sessions.data} characters={characters}
                xpCharacter={routeCharacter} />}
            {!isDemo && <GatheringNodePanel workspaceId={Guid.parse(workspaceId)} />}
            <GatherMateImport workspaceId={workspaceId} isDemo={isDemo} />
            <GatherMateRanking workspaceId={workspaceId} />
            {!isDemo && <GatherMateWaypointExport workspaceId={workspaceId} />}
        </>
    );
};

export const FarmingPage = () => {
    useScrollToAnchor();
    const { selected, isLoading } = useSelectedWorkspace();
    const { common, page } = useTranslation(farmingText);
    const places = useTranslation(placeNotesText);
    const farmOrBuy = useTranslation(farmOrBuyText);
    return (
        <section className='farming-page'>
            <h1 className='farming-page__title'>{page.title}</h1>
            <div className='farming-page__links'>
                {selected && <>
                    <AtlasLinkButton variant='outline' to={placeNotesLink(selected.id.toString())}>{places.title}</AtlasLinkButton>
                    <AtlasLinkButton variant='outline' to={`/farming/loot-log?workspace=${selected.id}`}>{page.lootLog}</AtlasLinkButton>
                    <AtlasLinkButton variant='outline' to={`/farming/drop-attempts?workspace=${selected.id}`}>{page.dropAttempts}</AtlasLinkButton>
                </>}
                <AtlasLinkButton variant='outline' to={selected ? `/farming/farm-or-buy?workspace=${selected.id}` : '/farming/farm-or-buy'}>
                    {farmOrBuy.title}
                </AtlasLinkButton>
            </div>
            {selected
                ? <FarmingLab key={selected.id.toString()} workspaceId={selected.id.toString()} isDemo={selected.isDemo} />
                : isLoading ? <p className='farming-page__muted'>{common.loading}</p> : <EmptyState reason='noImport' section='farming' message={page.noWorkspace} />}
        </section>
    );
};
