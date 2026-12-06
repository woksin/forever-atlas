// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { AuctionatorShoppingFormatter, auctionatorFormatVersion } from './auctionatorImportString';
import type { ShoppingExportLine } from './ShoppingExportLine';

export const AuctionatorShoppingExport = ({ lines, names, listName }: {
    lines: readonly ShoppingExportLine[]; names: ItemNames; listName: string;
}) => {
    const { export: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const [shown, setShown] = useState(false);
    const [status, setStatus] = useState<string>();
    const { value, omitted } = AuctionatorShoppingFormatter.format(
        lines.map(line => ({ ...line, name: itemName(line.itemId, names, line.name) })), listName);

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(value);
            setStatus(format.fill(text.copied, { label: text.labelImportString }));
        } catch {
            setStatus(text.auctionatorCopyFailed);
        }
    };

    return <>
        <Button size='small' variant='outlined' onClick={() => { setShown(!shown); setStatus(undefined); }}>{text.auctionator}</Button>
        {shown && <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <ExportNotice audience={ExportAudience.Private} />
            <Alert severity='info' variant='outlined'>{format.fill(text.auctionatorNote, { version: auctionatorFormatVersion })}</Alert>
            {omitted > 0 && <Alert severity='warning' variant='outlined'>{format.fill(text.auctionatorOmitted, { count: omitted })}</Alert>}
            {value && <>
                <TextField size='small' multiline minRows={2} value={value} slotProps={{ input: { readOnly: true } }} label={text.importString} />
                <Box><Button size='small' variant='outlined' onClick={copy}>{text.copyImportString}</Button></Box>
            </>}
            {status && <Typography variant='caption' role='status'>{status}</Typography>}
        </Box>}
    </>;
};
