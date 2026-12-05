// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Stack, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { glossaryTermKeys } from '../../../Glossary/glossaryTerms';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CatalogCoverageForWorkspace, type CatalogCoverageArea, type CatalogCoverageGaps } from './Report';
import { catalogCoverageText } from './catalogCoverageText';

const MissingEntries = ({ gaps, label }: { gaps?: CatalogCoverageGaps; label: string }) => {
    const text = useTranslation(catalogCoverageText);
    const { number } = useMessageFormat();
    if (gaps == null) return <>{text.notChecked}</>;
    return <>
        {number(gaps.count)}
        {gaps.sample.length > 0 && <Box component='details'>
            <summary aria-label={`${label}: ${text.missingIds}`}>{text.missingIds}</summary>
            <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{gaps.sample.join(', ')}</Typography>
        </Box>}
    </>;
};

const DataVersion = ({ area }: { area: CatalogCoverageArea }) => {
    const text = useTranslation(catalogCoverageText);
    const { fill } = useMessageFormat();
    return <Stack gap={0.5} sx={{ overflowWrap: 'anywhere' }}>
        {area.version && <span>{fill(text.versionValue, { version: area.version })}</span>}
        {area.build && <span>{fill(text.buildValue, { build: area.build })}</span>}
        <span>{area.freshness === 'fixture' ? text.fixture : text.unknownFreshness}</span>
        {area.mismatchedVersionReferences != null &&
            <span>{fill(text.mismatches, { count: area.mismatchedVersionReferences })}</span>}
    </Stack>;
};

const CoverageTable = ({ areas }: { areas: CatalogCoverageArea[] }) => {
    const text = useTranslation(catalogCoverageText);
    const { number } = useMessageFormat();
    return <CardTable size='small' aria-label={text.title} sx={{ overflowWrap: 'anywhere' }}>
        <TableHead><TableRow>
            <TableCell scope='col'>{text.area}</TableCell>
            <TableCell scope='col'>{text.entries}</TableCell>
            <TableCell scope='col'>{text.verified}</TableCell>
            <TableCell scope='col'>{text.unverified}</TableCell>
            <TableCell scope='col'>{text.foreverUnknown}</TableCell>
            <TableCell scope='col'>{text.gaps}</TableCell>
            <TableCell scope='col'>{text.version}</TableCell>
        </TableRow></TableHead>
        <TableBody>
            {areas.map(area => {
                const label = text.areas[area.key as keyof typeof text.areas] ?? area.key;
                return <TableRow key={area.key}>
                    <TableCell component='th' scope='row'>{label}</TableCell>
                    <TableCell>{number(area.entries)}</TableCell>
                    <TableCell>{number(area.verified)}</TableCell>
                    <TableCell>{number(area.unverified)}</TableCell>
                    <TableCell>{number(area.foreverUnknown)}</TableCell>
                    <TableCell><MissingEntries gaps={area.gaps} label={label} /></TableCell>
                    <TableCell><DataVersion area={area} /></TableCell>
                </TableRow>;
            })}
            <TableRow>
                <TableCell component='th' scope='row'>{text.areas.glossary}</TableCell>
                <TableCell>{number(glossaryTermKeys.length)}</TableCell>
                <TableCell>{text.notApplicable}</TableCell>
                <TableCell>{text.notApplicable}</TableCell>
                <TableCell>{text.notApplicable}</TableCell>
                <TableCell>{text.notApplicable}</TableCell>
                <TableCell>{text.notApplicable}</TableCell>
            </TableRow>
        </TableBody>
    </CardTable>;
};

const WorkspaceReport = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(catalogCoverageText);
    const { fill } = useMessageFormat();
    const [result, refresh] = CatalogCoverageForWorkspace.use({ workspaceId });
    const report = result.data;
    const areas = report?.areas ?? [];
    return <Box>
        <Button variant='outlined' disabled={result.isPerforming} onClick={() => refresh({ workspaceId })}>{text.refresh}</Button>
        <QueryState {...result} isEmpty={areas.length === 0} emptyMessage={text.unavailable}>
            {areas.length > 0 && <Stack gap={2} sx={{ mt: 2 }}>
                <Typography>{report?.observedBuild ? fill(text.observedBuild, { build: report.observedBuild }) : text.noObservedBuild}</Typography>
                <CoverageTable areas={areas} />
            </Stack>}
        </QueryState>
    </Box>;
};

export const catalogCoveragePath = '/settings/catalog-coverage';

export const CatalogCoveragePage = () => {
    const text = useTranslation(catalogCoverageText);
    const { selected } = useSelectedWorkspace();
    return <Stack gap={2}>
        <Typography variant='h1' component='h1'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <Typography color='text.secondary'>{text.scope}</Typography>
        <Typography color='text.secondary'>{text.verification}</Typography>
        <Typography color='text.secondary'>{text.missing}</Typography>
        {selected ? <WorkspaceReport key={selected.id.toString()} workspaceId={selected.id} /> :
            <Typography role='status'>{text.noWorkspace}</Typography>}
    </Stack>;
};
