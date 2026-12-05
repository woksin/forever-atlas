// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Chip, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AddonCompatibilityForWorkspace } from './Report/Report';
import { AdapterStatus } from './AdapterStatus';
import { InterfaceMatch } from './InterfaceMatch';
import { QueryState } from '../../Design/QueryState';

const adapterLabel: Record<AdapterStatus, string> = {
    [AdapterStatus.none]: 'No adapter',
    [AdapterStatus.planned]: 'Adapter planned',
    [AdapterStatus.supported]: 'Supported',
};

const dayMs = 24 * 60 * 60 * 1000;

/** The age of the newest SavedVariables file, from file timestamps only. */
const ageLabel = (written: Date[]): string => {
    if (written.length === 0) return 'Not written yet';
    const days = Math.floor((Date.now() - Math.max(...written.map(date => new Date(date).getTime()))) / dayMs);
    return days <= 0 ? 'Today' : days === 1 ? '1 day ago' : `${days} days ago`;
};

export const AddonCompatibilityPanel = ({ workspaceId }: { workspaceId?: string }) => {
    const [result] = AddonCompatibilityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const report = result.data[0];
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!report} emptyMessage='No addon report yet. Run "addons --send" with the connector, then return here.'>
            {report && <Stack spacing={2}>
                <Typography color='text.secondary'>
                    Scanned {new Date(report.scannedAt).toLocaleString()} against Interface {report.targetInterface}.
                    {report.truncated && ' The scan hit a size limit, so some addons may be missing.'}
                </Typography>
                {report.recommendations.map(text => <Alert key={text} severity='info'>{text}</Alert>)}
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Installed addons'>
                        <TableHead><TableRow>{['Addon', 'Interface', 'SavedVariables', 'Category and overlap', 'Adapter', 'Licence note'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                        <TableBody>
                            {report.addons.map(addon => (
                                <TableRow key={addon.folder}>
                                    <TableCell>{addon.title ?? addon.folder}{addon.version ? ` ${addon.version}` : ''}</TableCell>
                                    <TableCell>
                                        {addon.interfaceMatch === InterfaceMatch.matches && <Chip size='small' color='success' label={`Matches ${report.targetInterface}`} />}
                                        {addon.interfaceMatch === InterfaceMatch.different && <Chip size='small' color='warning' label={`Declares ${addon.interfaces.join(', ')}`} />}
                                        {addon.interfaceMatch === InterfaceMatch.undeclared && <Chip size='small' label='Not declared' />}
                                    </TableCell>
                                    <TableCell>{addon.savedVariables.length === 0 ? 'None declared' : ageLabel(addon.files.map(file => file.lastWrite))}</TableCell>
                                    <TableCell>
                                        {addon.known ? `${addon.known.category}. ${addon.known.overlap}` : 'Not in the known-addon catalog.'}
                                        {addon.known?.savedVariablesSchema && <Typography variant='caption' display='block'>{addon.known.savedVariablesSchema}</Typography>}
                                        {addon.known?.sourceRevision && <Typography variant='caption' display='block' sx={{ overflowWrap: 'anywhere' }}>Schema pin: {addon.known.sourceRevision}</Typography>}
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
    );
};
