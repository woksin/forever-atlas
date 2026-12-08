// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { AddonCompatibilityForWorkspace } from './Report/Report';
import { AdapterDriftNotice } from '../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { LatestClientProbeForWorkspace } from '../../Accounts/Import/BuildMarkers/BuildMarkers';
import { ClientChangeNotices } from '../../Accounts/Import/ClientChanges/ClientChangeNotices';
import { AdapterDriftForWorkspace } from '../../Accounts/Import/AdapterDrift/Reporting/Reporting';
import { AdapterStatus } from './AdapterStatus';
import { InterfaceMatch } from './InterfaceMatch';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';
import './AddonCompatibilityPanel.css';

const dayMs = 24 * 60 * 60 * 1000;

// All folder names are unverified on Forever (ADR 0137). Keep these in sync with Coexistence.lua.
const qolOverlaps = [
    { folders: ['leatrix_plus', 'leatrix_plus_classic'], name: 'Leatrix Plus', helpers: 'all' },
    { folders: ['scrap'], name: 'Scrap', helpers: 'merchant' },
    { folders: ['dejunk'], name: 'Dejunk', helpers: 'junk' },
    { folders: ['bagnon_itemlevel'], name: 'Bagnon ItemLevel', helpers: 'itemLevel' },
    { folders: ['specbistooltip'], name: 'SpecBisTooltip', helpers: 'itemLevel' },
    { folders: ['tiptac'], name: 'TipTac', helpers: 'itemLevel' },
    { folders: ['tiptacreborn'], name: 'TipTac Reborn', helpers: 'itemLevel' },
    { folders: ['tinytooltip'], name: 'TinyTooltip', helpers: 'itemLevel' },
    { folders: ['questreward'], name: 'QuestReward', helpers: 'questRewards' },
] as const;

/** The age of the newest SavedVariables file, from file timestamps only. */
const useAgeLabel = () => {
    const { addons: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    return (written: Date[]): string => {
        if (written.length === 0) return text.notWritten;
        const days = Math.floor((Date.now() - Math.max(...written.map(date => new Date(date).getTime()))) / dayMs);
        return days <= 0 ? text.today : days === 1 ? text.dayAgo : format.fill(text.daysAgo, { count: days });
    };
};

const useOverlapLabel = () => {
    const { addons: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    return (folder: string, known?: { category: string; overlap: string } | null): string => {
        const normalized = folder.toLowerCase();
        const overlap = qolOverlaps.find(entry => entry.folders.some(candidate => candidate === normalized));
        if (!overlap) return known ? `${known.category}. ${known.overlap}` : text.notInCatalog;
        return format.fill(text.qolOverlap.potential, { addon: overlap.name, helpers: text.qolOverlap.helpers[overlap.helpers] });
    };
};

export const AddonCompatibilityPanel = ({ workspaceId }: { workspaceId?: string }) => {
    const { addons: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    const ageLabel = useAgeLabel();
    const overlapLabel = useOverlapLabel();
    const adapterLabel: Record<AdapterStatus, string> = {
        [AdapterStatus.none]: text.adapters.none,
        [AdapterStatus.planned]: text.adapters.planned,
        [AdapterStatus.supported]: text.adapters.supported,
    };
    const [result] = AddonCompatibilityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [drift] = AdapterDriftForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [probeResult] = LatestClientProbeForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const probe = probeResult.hasData && probeResult.data?.workspaceId?.toString() === workspaceId ? probeResult.data : undefined;
    const report = result.data.find(item => item.id.toString() === workspaceId);
    const folders = new Set(report?.addons.map(addon => addon.folder.toLowerCase()));
    const dependencies = (names?: readonly string[] | null) => names == null ? text.unknown : names.join(', ') || text.noneDeclared;
    const missing = (names?: readonly string[] | null) => {
        if (names == null) return text.unknown;
        if (names.length === 0) return text.noneDeclared;
        const absent = names.filter(name => !folders.has(name.toLowerCase()));
        if (absent.length === 0) return text.allFound;
        return format.fill(report?.truncated ? text.notSeen : text.missingRequired, { names: absent.join(', ') });
    };
    return (
        <div className='addon-compatibility'>
            <ClientChangeNotices workspaceId={workspaceId} />
            {drift.isSuccess && drift.data.map(finding => <AdapterDriftNotice key={finding.adapterId} finding={finding} />)}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!report} emptyMessage={text.empty}>
                {report && <div className='addon-compatibility'>
                    <p className='addon-compatibility__note'>
                        {format.fill(text.scanned, { when: format.dateTime(report.scannedAt), interface: report.targetInterface })}
                        {report.truncated && text.truncated}
                    </p>
                    <p className='addon-compatibility__note'>
                        {probe?.observedAt == null ? text.clientUnknown : format.fill(text.observedClient, {
                            build: probe.build ?? text.unknown, interface: probe.interfaceVersion ?? text.unknown, when: format.dateTime(probe.observedAt),
                        })}
                    </p>
                    <p className='addon-compatibility__note addon-compatibility__note--small'>{text.reviewLimits}</p>
                    {report.recommendations.map(recommendation => <div key={recommendation} role='alert'><Message severity='info' text={recommendation} live={false} /></div>)}
                    <NativeCardTable aria-label={text.tableAria} layout='scroll'>
                            <thead><tr>{text.headings.map(h => <th scope='col' key={h}>{h}</th>)}</tr></thead>
                            <tbody>
                                {report.addons.map(addon => (
                                    <tr key={addon.folder}>
                                        <th scope='row'>{addon.title ?? addon.folder}{addon.version ? ` ${addon.version}` : ''}</th>
                                        <td>
                                            {addon.interfaceMatch === InterfaceMatch.matches && <Tag severity='success' value={format.fill(text.matches, { interface: report.targetInterface })} />}
                                            {addon.interfaceMatch === InterfaceMatch.different && <Tag severity='warn' value={format.fill(text.declares, { interfaces: addon.interfaces.join(', ') })} />}
                                            {addon.interfaceMatch === InterfaceMatch.undeclared && <Tag severity='secondary' value={text.notDeclared} />}
                                        </td>
                                        <td>
                                            {addon.interfaces.length === 0 ? text.comparisonUnknown : probe?.interfaceVersion == null ?
                                                `${addon.interfaces.join(', ')} · ${text.comparisonUnknown}` : format.fill(addon.interfaces.includes(probe.interfaceVersion) ? text.observedMatch : text.observedMismatch, {
                                                    interfaces: addon.interfaces.join(', '), interface: probe.interfaceVersion,
                                                })}
                                        </td>
                                        <td>
                                            <p className='addon-compatibility__line'>{format.fill(text.required, { names: dependencies(addon.requiredDependencies) })}</p>
                                            <p className='addon-compatibility__line'>{format.fill(text.optional, { names: dependencies(addon.optionalDependencies) })}</p>
                                            <p className='addon-compatibility__line'>{missing(addon.requiredDependencies)}</p>
                                        </td>
                                        <td>{addon.newestFileAt == null ? text.unknown : format.dateTime(addon.newestFileAt)}</td>
                                        <td>{addon.savedVariables.length === 0 ? text.noneDeclared : ageLabel(addon.files.map(file => file.lastWrite))}</td>
                                        <td>
                                            {overlapLabel(addon.folder, addon.known)}
                                            {addon.known?.savedVariablesSchema && <small className='addon-compatibility__caption'>{addon.known.savedVariablesSchema}</small>}
                                            {addon.known?.sourceRevision && <small className='addon-compatibility__caption addon-compatibility__caption--wrap'>{format.fill(text.schemaPin, { revision: addon.known.sourceRevision })}</small>}
                                        </td>
                                        <td>{addon.known ? adapterLabel[addon.known.adapter as AdapterStatus] : '-'}</td>
                                        <td>{addon.known?.licence ?? '-'}</td>
                                    </tr>
                                ))}
                            </tbody>
                    </NativeCardTable>
                </div>}
            </QueryState>
        </div>
    );
};
