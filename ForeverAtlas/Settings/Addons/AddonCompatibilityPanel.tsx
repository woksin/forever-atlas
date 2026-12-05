// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Chip, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AddonCompatibilityForWorkspace } from './Report/Report';
import { AdapterDriftNotice } from '../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { LatestClientProbeForWorkspace } from '../../Accounts/Import/BuildMarkers/BuildMarkers';
import { ClientChangeNotices } from '../../Accounts/Import/ClientChanges/ClientChangeNotices';
import { AdapterDriftForWorkspace } from '../../Accounts/Import/AdapterDrift/Reporting/Reporting';
import { AdapterStatus } from './AdapterStatus';
import { InterfaceMatch } from './InterfaceMatch';
import { scrollTableSx } from '../../Design/responsive';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';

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
        <Stack spacing={2}>
            <ClientChangeNotices workspaceId={workspaceId} />
            {drift.isSuccess && drift.data.map(finding => <AdapterDriftNotice key={finding.adapterId} finding={finding} />)}
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!report} emptyMessage={text.empty}>
                {report && <Stack spacing={2}>
                    <Typography color='text.secondary'>
                        {format.fill(text.scanned, { when: format.dateTime(report.scannedAt), interface: report.targetInterface })}
                        {report.truncated && text.truncated}
                    </Typography>
                    <Typography color='text.secondary'>
                        {probe?.observedAt == null ? text.clientUnknown : format.fill(text.observedClient, {
                            build: probe.build ?? text.unknown, interface: probe.interfaceVersion ?? text.unknown, when: format.dateTime(probe.observedAt),
                        })}
                    </Typography>
                    <Typography variant='body2' color='text.secondary'>{text.reviewLimits}</Typography>
                    {report.recommendations.map(recommendation => <Alert key={recommendation} severity='info'>{recommendation}</Alert>)}
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label={text.tableAria} sx={scrollTableSx}>
                            <TableHead><TableRow>{text.headings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                            <TableBody>
                                {report.addons.map(addon => (
                                    <TableRow key={addon.folder}>
                                        <TableCell component='th' scope='row'>{addon.title ?? addon.folder}{addon.version ? ` ${addon.version}` : ''}</TableCell>
                                        <TableCell>
                                            {addon.interfaceMatch === InterfaceMatch.matches && <Chip size='small' color='success' label={format.fill(text.matches, { interface: report.targetInterface })} />}
                                            {addon.interfaceMatch === InterfaceMatch.different && <Chip size='small' color='warning' label={format.fill(text.declares, { interfaces: addon.interfaces.join(', ') })} />}
                                            {addon.interfaceMatch === InterfaceMatch.undeclared && <Chip size='small' label={text.notDeclared} />}
                                        </TableCell>
                                        <TableCell>
                                            {addon.interfaces.length === 0 ? text.comparisonUnknown : probe?.interfaceVersion == null ?
                                                `${addon.interfaces.join(', ')} · ${text.comparisonUnknown}` : format.fill(addon.interfaces.includes(probe.interfaceVersion) ? text.observedMatch : text.observedMismatch, {
                                                    interfaces: addon.interfaces.join(', '), interface: probe.interfaceVersion,
                                                })}
                                        </TableCell>
                                        <TableCell>
                                            <Typography variant='body2'>{format.fill(text.required, { names: dependencies(addon.requiredDependencies) })}</Typography>
                                            <Typography variant='body2'>{format.fill(text.optional, { names: dependencies(addon.optionalDependencies) })}</Typography>
                                            <Typography variant='body2'>{missing(addon.requiredDependencies)}</Typography>
                                        </TableCell>
                                        <TableCell>{addon.newestFileAt == null ? text.unknown : format.dateTime(addon.newestFileAt)}</TableCell>
                                        <TableCell>{addon.savedVariables.length === 0 ? text.noneDeclared : ageLabel(addon.files.map(file => file.lastWrite))}</TableCell>
                                        <TableCell>
                                            {overlapLabel(addon.folder, addon.known)}
                                            {addon.known?.savedVariablesSchema && <Typography variant='caption' display='block'>{addon.known.savedVariablesSchema}</Typography>}
                                            {addon.known?.sourceRevision && <Typography variant='caption' display='block' sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.schemaPin, { revision: addon.known.sourceRevision })}</Typography>}
                                        </TableCell>
                                        <TableCell>{addon.known ? adapterLabel[addon.known.adapter as AdapterStatus] : '-'}</TableCell>
                                        <TableCell>{addon.known?.licence ?? '-'}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                </Stack>}
            </QueryState>
        </Stack>
    );
};
