// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { type ReactNode, useId, useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { ShoppingExportLine } from './ShoppingExportLine';
import { toCsv, toPlainText } from './shoppingListFormats';
import { AuctionatorShoppingExport } from './AuctionatorShoppingExport';
import { PrintActions } from '../../../Design/PrintActions';
import '../../workshop.css';

const fixtureFileTag = 'fixture';
// Dropdown options need a non-empty key, so "no item" is a sentinel mapped back to the empty selection.
const noSource = 'none';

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
    const sourceFieldId = useId();
    const [sourceItemId, setSourceItemId] = useState('');
    const sourceLine = lines.find(line => String(line.itemId) === sourceItemId);
    const [status, setStatus] = useState<string>();
    const plain = toPlainText(lines);
    const csv = toCsv(lines);

    const copy = async (value: string, label: string) => {
        try {
            await navigator.clipboard.writeText(value);
            setStatus(format.fill(text.copied, { label }));
        } catch {
            setStatus(format.fill(text.copyFailed, { label }));
        }
    };

    return (
        <div className='workshop-stack workshop-stack--tight' aria-label={text.ariaLabel}>
            <div className='workshop-form'>
                <div className='workshop-field'>
                    <label id={`${sourceFieldId}-label`} htmlFor={sourceFieldId} className='workshop-field__label'>{text.checkSources}</label>
                    <Dropdown<string | null> id={sourceFieldId} aria-labelledby={`${sourceFieldId}-label`} className='workshop-dropdown' placeholder=''
                        value={sourceLine ? sourceItemId : noSource} onChange={next => setSourceItemId(next == null || next === noSource ? '' : next)}
                        options={[{ value: noSource, label: text.chooseItem }, ...lines.map(line => ({ value: String(line.itemId), label: itemName(line.itemId, names, line.name) }))]} />
                </div>
                {sourceLine && <WhereToGetIt key={sourceLine.itemId} workspaceId={workspaceId} itemId={sourceLine.itemId} />}
            </div>
            <p className='workshop-subheading'>{text.title}</p>
            <div className='workshop-row'>
                <ExportNotice audience={ExportAudience.Private} />
                <Button type='button' size='small' variant='outline' onClick={() => copy(plain, text.labelList)}>{text.copyText}</Button>
                <Button type='button' size='small' variant='outline' onClick={() => download(plain, `forever-atlas-shopping-list-${fileTag}.txt`, 'text/plain;charset=utf-8')}>{text.downloadText}</Button>
                <Button type='button' size='small' variant='outline' onClick={() => copy(csv, text.labelCsv)}>{text.copyCsv}</Button>
                <Button type='button' size='small' variant='outline' onClick={() => download(csv, `forever-atlas-shopping-list-${fileTag}.csv`, 'text/csv;charset=utf-8')}>{text.downloadCsv}</Button>
            </div>
            <AuctionatorShoppingExport lines={lines} names={names} listName={fileTag === 'restock' ? 'Forever Atlas Restock' : 'Forever Atlas'} />
            <PrintActions audience={ExportAudience.Private} />
            <span className='workshop-text workshop-text--caption workshop-text--secondary'>
                {caption ?? <>{text.caption}{saved ? text.captionSaved : text.captionLive}{text.captionEnd}</>}
            </span>
            {status && <span className='workshop-text workshop-text--caption' role='status'>{status}</span>}
        </div>
    );
};
