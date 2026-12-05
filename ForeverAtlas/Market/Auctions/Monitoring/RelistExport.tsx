// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { OwnAuction } from './Monitoring';
import { relistUnitCopper } from './relistPrice';

const tsvCell = (value: string | number | undefined) => {
    const text = String(value ?? '').replace(/[\t\r\n]/g, ' ');
    return /^\s*[=+\-@]/.test(text) ? `'${text}` : text;
};

interface RelistExportProps {
    rows: readonly OwnAuction[];
    step?: number;
}

const toTsv = ({ rows, step }: RelistExportProps) => {
    const now = Date.now();
    const suggestions = rows.flatMap(row => {
        const unitCopper = relistUnitCopper(row, step, now);
        if (unitCopper === undefined || !row.ask) return [];
        const { listing, ask } = row;
        return [[listing.marketKey, listing.auctionId, listing.itemId, listing.quantity, listing.stackBuyoutCopper, ask.unitCopper,
            ask.observedAt.toISOString(), ask.providerId, ask.factType, step, unitCopper, unitCopper * listing.quantity].map(tsvCell).join('\t')];
    });
    if (!suggestions.length) return undefined;

    const columns = ['market', 'auctionId', 'itemId', 'quantity', 'ownStackBuyoutCopper', 'minAskUnitCopper',
        'askObservedAt', 'askSource', 'askFactType', 'undercutStepCopper', 'suggestedUnitCopper', 'suggestedStackCopper'];
    return [columns.join('\t'), ...suggestions].join('\r\n') + '\r\n';
};

export const RelistExport = (props: RelistExportProps) => {
    const [status, setStatus] = useState<string>();
    if (!props.rows.some(row => relistUnitCopper(row, props.step) !== undefined)) {
        return status ? <Typography variant='caption' role='status'>{status}</Typography> : null;
    }

    const currentTsv = () => {
        const tsv = toTsv(props);
        if (!tsv) setStatus('No suggestions are still current.');
        return tsv;
    };

    const copy = async () => {
        const tsv = currentTsv();
        if (!tsv) return;
        try {
            await navigator.clipboard.writeText(tsv);
            setStatus('Copied relist suggestions.');
        } catch {
            setStatus('Could not copy relist suggestions. Download the TSV instead.');
        }
    };

    const download = () => {
        const tsv = currentTsv();
        if (!tsv) return;
        const url = URL.createObjectURL(new Blob([tsv], { type: 'text/tab-separated-values;charset=utf-8' }));
        const link = document.createElement('a');
        link.href = url;
        link.download = 'forever-atlas-relist-suggestions.tsv';
        try {
            document.body.append(link);
            link.click();
        } finally {
            link.remove();
            setTimeout(() => URL.revokeObjectURL(url), 1000);
        }
    };

    return (
        <Stack spacing={1} aria-label='Export relist suggestions'>
            <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap'>
                <Button size='small' variant='outlined' onClick={copy}>Copy suggestions as TSV</Button>
                <Button size='small' variant='outlined' onClick={download}>Download TSV</Button>
            </Stack>
            <Typography variant='caption' color='text.secondary'>Suggestions only, in copper. Character names are not included.</Typography>
            {status && <Typography variant='caption' role='status'>{status}</Typography>}
        </Stack>
    );
};
