// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useId, useState } from 'react';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { AuctionatorShoppingFormatter, auctionatorFormatVersion } from './auctionatorImportString';
import type { ShoppingExportLine } from './ShoppingExportLine';
import '../../workshop.css';

export const AuctionatorShoppingExport = ({ lines, names, listName }: {
    lines: readonly ShoppingExportLine[]; names: ItemNames; listName: string;
}) => {
    const { export: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const importId = useId();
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
        <Button type='button' size='small' variant='outline' onClick={() => { setShown(!shown); setStatus(undefined); }}>{text.auctionator}</Button>
        {shown && <div className='workshop-stack workshop-stack--tight'>
            <ExportNotice audience={ExportAudience.Private} />
            <div role='alert'><Message severity='info' text={format.fill(text.auctionatorNote, { version: auctionatorFormatVersion })} live={false} /></div>
            {omitted > 0 && <div role='alert'><Message severity='warn' text={format.fill(text.auctionatorOmitted, { count: omitted })} live={false} /></div>}
            {value && <>
                <div className='workshop-field'>
                    <label className='workshop-field__label' htmlFor={importId}>{text.importString}</label>
                    <TextArea id={importId} rows={2} value={value} readOnly />
                </div>
                <div><Button type='button' size='small' variant='outline' onClick={copy}>{text.copyImportString}</Button></div>
            </>}
            {status && <span className='workshop-text workshop-text--caption' role='status'>{status}</span>}
        </div>}
    </>;
};
