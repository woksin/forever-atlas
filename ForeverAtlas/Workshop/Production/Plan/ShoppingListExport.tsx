// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { ShoppingExportLine } from './ShoppingExportLine';
import { toCsv, toPlainText } from './shoppingListFormats';
import { auctionatorFormatWarning, toAuctionatorImportString } from './auctionatorImportString';
import { PrintActions } from '../../../Design/PrintActions';
import { stackedFormSx } from '../../../Design/responsive';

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
export const ShoppingListExport = ({ lines, saved = false, workspaceId, fileTag = fixtureFileTag, caption }: { lines: readonly ShoppingExportLine[]; saved?: boolean; workspaceId: Guid; fileTag?: string; caption?: ReactNode }) => {
    const { export: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const names = useItemNames(workspaceId);
    const [sourceItemId, setSourceItemId] = useState('');
    const sourceLine = lines.find(line => String(line.itemId) === sourceItemId);
    const [status, setStatus] = useState<string>();
    const [showAuctionator, setShowAuctionator] = useState(false);
    const plain = toPlainText(lines);
    const csv = toCsv(lines);
    const auctionator = toAuctionatorImportString(lines);

    const copy = async (value: string, label: string) => {
        try {
            await navigator.clipboard.writeText(value);
            setStatus(format.fill(text.copied, { label }));
        } catch {
            setStatus(format.fill(text.copyFailed, { label }));
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }} aria-label={text.ariaLabel}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx }}>
                <TextField select label={text.checkSources} size='small' sx={{ minWidth: 200 }}
                    value={sourceLine ? sourceItemId : ''} onChange={event => setSourceItemId(event.target.value)}>
                    <MenuItem value=''>{text.chooseItem}</MenuItem>
                    {lines.map(line => <MenuItem key={line.itemId} value={String(line.itemId)}>
                        <ItemLabel itemId={line.itemId} names={names} fallback={line.name} />
                    </MenuItem>)}
                </TextField>
                {sourceLine && <WhereToGetIt key={sourceLine.itemId} workspaceId={workspaceId} itemId={sourceLine.itemId} />}
            </Box>
            <Typography variant='subtitle2'>{text.title}</Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button size='small' variant='outlined' onClick={() => copy(plain, text.labelList)}>{text.copyText}</Button>
                <Button size='small' variant='outlined' onClick={() => download(plain, `forever-atlas-shopping-list-${fileTag}.txt`, 'text/plain;charset=utf-8')}>{text.downloadText}</Button>
                <Button size='small' variant='outlined' onClick={() => copy(csv, text.labelCsv)}>{text.copyCsv}</Button>
                <Button size='small' variant='outlined' onClick={() => download(csv, `forever-atlas-shopping-list-${fileTag}.csv`, 'text/csv;charset=utf-8')}>{text.downloadCsv}</Button>
                <Button size='small' variant='outlined' onClick={() => setShowAuctionator(shown => !shown)}>{text.auctionator}</Button>
            </Box>
            {showAuctionator && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Alert severity='warning' variant='outlined'>{auctionatorFormatWarning}{text.auctionatorNote}</Alert>
                    <TextField size='small' multiline minRows={2} value={auctionator} slotProps={{ input: { readOnly: true } }} label={text.importString} />
                    <Box><Button size='small' variant='outlined' onClick={() => copy(auctionator, text.labelImportString)}>{text.copyImportString}</Button></Box>
                </Box>
            )}
            <PrintActions />
            <Typography variant='caption' color='text.secondary'>
                {caption ?? <>{text.caption}{saved ? text.captionSaved : text.captionLive}{text.captionEnd}</>}
            </Typography>
            {status && <Typography variant='caption' role='status'>{status}</Typography>}
        </Box>
    );
};
