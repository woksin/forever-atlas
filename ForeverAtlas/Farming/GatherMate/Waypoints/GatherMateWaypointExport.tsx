// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, ComboBox } from '@cratis/components/Common';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useId, useMemo, useState } from 'react';
import { FreeTextSuggestInput } from '../../../Design/FreeTextSuggestInput';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { GatherMateWaypointsForWorkspace } from './Waypoints';
import { WaypointCommands } from './WaypointCommands';
import { decodeCoordinate, mapPercent } from './waypointRoute';
import './GatherMateWaypoints.css';

type ImportedNode = Readonly<{ mapId: number; category: string; nodeTypeId: number; packedCoordinate: number }>;

const typeLabel = (node: ImportedNode) => `${node.category} ID ${node.nodeTypeId}`;

const MapRoutePlanner = ({ workspaceId, mapId, nodes }: { workspaceId: string; mapId: number; nodes: readonly ImportedNode[] }) => {
    const [types, setTypes] = useState<string[]>([]);
    const [start, setStart] = useState<string | null>(null);
    const startId = useId();
    const typesId = useId();
    const [showCommands, setShowCommands] = useState(false);
    const { waypoints: text } = useTranslation(farmingText);
    const typeOptions = useMemo(() => [...new Set(nodes.map(typeLabel))].map(label => ({ key: label, label })), [nodes]);
    const points = useMemo(() => {
        const selected = new Set(types);
        return nodes.filter(node => selected.has(typeLabel(node))).map(node => {
            const { x, y } = decodeCoordinate(node.packedCoordinate);
            return { x, y, label: `${mapPercent(x)}, ${mapPercent(y)} · ${typeLabel(node)}` };
        });
    }, [nodes, types]);
    const startOptions = useMemo(() => points.map(point => ({ key: point.label, label: point.label })), [points]);
    const startIndex = start ? points.findIndex(point => point.label === start) : -1;

    return (
        <>
            <div className='gather-mate-waypoints__field'>
                <label id={`${typesId}-label`} htmlFor={typesId}>{text.nodeTypes}</label>
                <FreeTextSuggestInput multiple id={typesId} aria-labelledby={`${typesId}-label`} options={typeOptions} selected={types}
                    removeLabel={option => fillTemplate(text.removeNodeType, { name: option.label })}
                    onSelectedChange={value => { setTypes(value); setStart(null); setShowCommands(false); }} />
            </div>
            <div className='gather-mate-waypoints__field'>
                <label htmlFor={startId}>{text.startingNode}</label>
                <ComboBox id={startId} options={startOptions} value={start} disabled={points.length === 0} aria-describedby={`${startId}-help`}
                    onChange={value => { setStart(value); setShowCommands(false); }} />
                <small id={`${startId}-help`} className='gather-mate-waypoints__caption gather-mate-waypoints__caption--muted'>{text.startingNodeHint}</small>
            </div>
            <div className='gather-mate-waypoints__row'>
                <Button variant='outline' disabled={startIndex < 0} onClick={() => setShowCommands(!showCommands)} aria-expanded={showCommands}>
                    {showCommands ? text.closePreview : text.generate}
                </Button>
            </div>
            {showCommands && startIndex >= 0 && <WaypointCommands workspaceId={workspaceId} mapId={mapId} points={points} startIndex={startIndex} />}
        </>
    );
};

const MapSelector = ({ workspaceId, nodes }: { workspaceId: string; nodes: readonly ImportedNode[] }) => {
    const [mapId, setMapId] = useState<number | null>(null);
    const mapFieldId = useId();
    const { waypoints: text } = useTranslation(farmingText);
    const maps = useMemo(() => [...new Set(nodes.map(node => node.mapId))].sort((a, b) => a - b), [nodes]);
    const mapOptions = useMemo(() => maps.map(id => ({ key: String(id), label: fillTemplate(text.map, { id }) })), [maps, text.map]);
    const nodesOnMap = useMemo(() => nodes.filter(node => node.mapId === mapId), [nodes, mapId]);
    return (
        <>
            <div className='gather-mate-waypoints__field'>
                <label htmlFor={mapFieldId}>{text.mapField}</label>
                <ComboBox id={mapFieldId} options={mapOptions} value={mapId === null ? null : String(mapId)}
                    onChange={value => setMapId(value === null ? null : Number(value))} />
            </div>
            {mapId !== null && <MapRoutePlanner key={mapId} workspaceId={workspaceId} mapId={mapId} nodes={nodesOnMap} />}
        </>
    );
};

const ImportedRoutes = ({ workspaceId }: { workspaceId: string }) => {
    const [result] = GatherMateWaypointsForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const snapshot = result.data[0];
    const { waypoints: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!snapshot} emptyMessage={text.empty}>
            {snapshot && <>
                <span className='gather-mate-waypoints__caption gather-mate-waypoints__caption--muted'>{fillTemplate(text.snapshot, { when: formatInstant(snapshot.importedAt, undefined, locale) })}</span>
                <MapSelector key={snapshot.fingerprint} workspaceId={workspaceId} nodes={snapshot.nodes} />
            </>}
        </QueryState>
    );
};

export const GatherMateWaypointExport = ({ workspaceId }: { workspaceId: string }) => {
    const [open, setOpen] = useState(false);
    const { waypoints: text } = useTranslation(farmingText);
    return (
        <Panel title={text.title}>
            <p className='gather-mate-waypoints__body gather-mate-waypoints__body--muted'>
                {text.intro}
            </p>
            <div className='gather-mate-waypoints__row'>
                <Button variant='ghost' onClick={() => setOpen(!open)} aria-expanded={open}>{open ? text.close : text.open}</Button>
            </div>
            {open && <ImportedRoutes key={workspaceId} workspaceId={workspaceId} />}
        </Panel>
    );
};
