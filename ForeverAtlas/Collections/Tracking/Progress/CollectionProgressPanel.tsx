// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { WhoStillNeedsIt } from './WhoStillNeedsIt';
import { Paper, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding } from '../../../Design/responsive';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import { CollectionProgressInWorkspace, type CollectionProgress, type CollectionSection } from './Progress';
import { collectionProgressText } from './collectionProgressText';

const Section = ({ section }: { section: CollectionSection }) => {
    const text = useTranslation(collectionProgressText);
    const { format } = useMarketFormat();
    const kind = text.kinds[section.kind as keyof typeof text.kinds];
    return <>
        <details>
            <summary>{kind} · {section.observed.length ? format.fill(text.observed, { count: format.number(section.observed.length) }) : text.noEvidence}
                {section.catalogCount != null && section.catalogObservedCount != null && ` · ${format.fill(text.covered, {
                    seen: format.number(section.catalogObservedCount), total: format.number(section.catalogCount),
                })}`}</summary>
            {section.observed.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>{section.observed.join(' · ')}</Typography>}
        </details>
        {section.notObserved.length > 0 && <details>
            <summary>{kind} · {text.missing}</summary>
            <Typography variant='body2' color='text.secondary'>{text.missingNotice}</Typography>
            <Typography>{section.notObserved.join(' · ')}</Typography>
        </details>}
    </>;
};

const Scope = ({ row }: { row: CollectionProgress }) => {
    const text = useTranslation(collectionProgressText);
    const { dateTime, price, format } = useMarketFormat();
    return <Paper variant='outlined' sx={{ p: panelPadding }}>
        <Stack spacing={0.5}>
            <Typography variant='h3' component='h3'>{row.character ? format.fill(text.character, { name: row.character }) : text.workspace}</Typography>
            {row.isDemo && <Typography variant='caption'>{text.demo}</Typography>}
            {row.character && <Typography variant='body2' color='text.secondary'>{format.fill(text.context, {
                account: row.accountAlias ?? text.unknown, ruleset: row.ruleset && row.ruleset !== 'Unknown' ? row.ruleset : text.unknown,
            })}</Typography>}
            {row.sections.map(section => <Section key={section.kind} section={section} />)}
            {(row.reputations.length > 0 || row.vendors.length > 0) && <details>
                <summary>{text.next}</summary>
                {row.reputations.map(row => <Typography key={row.label}>{format.fill(text.reputation, {
                    name: row.label, points: format.number(row.remaining),
                })}</Typography>)}
                {row.vendors.length > 0 && <Typography variant='body2' color='text.secondary'>{text.vendorNotice}</Typography>}
                {row.vendors.map(row => <Typography key={row.itemId}>{format.fill(text.vendor, {
                    name: row.name ?? `#${row.itemId}`, vendor: row.vendor, zone: row.zone, price: price(row.priceCopper), time: dateTime(row.observedAt),
                })}</Typography>)}
            </details>}
        </Stack>
    </Paper>;
};

export const CollectionProgressPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(collectionProgressText);
    const [result] = CollectionProgressInWorkspace.use({ workspaceId });
    return <Stack component='section' spacing={1.5} aria-labelledby='collection-progress-title'>
        <Typography variant='h2' component='h2' id='collection-progress-title'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.notice}</Typography>
        <QueryState {...result} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            {result.data.length > 0 && <WhoStillNeedsIt key={workspaceId.toString()} rows={result.data} />}
            {result.data.map(row => <Scope key={row.characterId?.toString() ?? 'alts'} row={row} />)}
        </QueryState>
    </Stack>;
};
