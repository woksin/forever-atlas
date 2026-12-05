// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { ShoppingExportLine } from './ShoppingExportLine';
import { toCsv, toPlainText } from './shoppingListFormats';
import { auctionatorFormatWarning, toAuctionatorImportString } from './auctionatorImportString';

const fixtureFileTag = 'fixture';

const download = (text: string, fileName: string, type: string): void => {
    const file = new Blob([text], { type });
    const link = document.createElement('a');
    const url = URL.createObjectURL(file);
    link.href = url;
    link.download = fileName;
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};

/** Copies or downloads the shopping list (already after reserves and observed stock) as text, CSV or an Auctionator import string. */
export const ShoppingListExport = ({ lines, saved = false }: { lines: readonly ShoppingExportLine[]; saved?: boolean }) => {
    const [status, setStatus] = useState<string>();
    const [showAuctionator, setShowAuctionator] = useState(false);
    const text = toPlainText(lines);
    const csv = toCsv(lines);
    const auctionator = toAuctionatorImportString(lines);

    const copy = async (value: string, label: string) => {
        try {
            await navigator.clipboard.writeText(value);
            setStatus(`Copied ${label}.`);
        } catch {
            setStatus(`Could not copy ${label}. Download it instead.`);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }} aria-label='Export shopping list'>
            <Typography variant='subtitle2'>Export shopping list</Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button size='small' variant='outlined' onClick={() => copy(text, 'the list')}>Copy as text</Button>
                <Button size='small' variant='outlined' onClick={() => download(text, `forever-atlas-shopping-list-${fixtureFileTag}.txt`, 'text/plain;charset=utf-8')}>Download text</Button>
                <Button size='small' variant='outlined' onClick={() => copy(csv, 'the CSV')}>Copy as CSV</Button>
                <Button size='small' variant='outlined' onClick={() => download(csv, `forever-atlas-shopping-list-${fixtureFileTag}.csv`, 'text/csv;charset=utf-8')}>Download CSV</Button>
                <Button size='small' variant='outlined' onClick={() => setShowAuctionator(shown => !shown)}>Auctionator shopping list import string</Button>
            </Box>
            {showAuctionator && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Alert severity='warning' variant='outlined'>{auctionatorFormatWarning} Exact-name search terms, no prices.</Alert>
                    <TextField size='small' multiline minRows={2} value={auctionator} slotProps={{ input: { readOnly: true } }} label='Import string (unverified format)' />
                    <Box><Button size='small' variant='outlined' onClick={() => copy(auctionator, 'the import string')}>Copy import string</Button></Box>
                </Box>
            )}
            <Typography variant='caption' color='text.secondary'>
                Item names come from the synthetic fixture catalog and are not verified game data. {saved ? 'This is the saved shopping list, including any steps already checked off.' : 'The list covers what is still to buy after reserves and observed transferable stock.'} The CSV max unit price is in copper and is filled only from a {saved ? 'then-fresh' : 'fresh'} auction ask; otherwise it is empty. Character names are never included. Nothing is bought for you.
            </Typography>
            {status && <Typography variant='caption' role='status'>{status}</Typography>}
        </Box>
    );
};
