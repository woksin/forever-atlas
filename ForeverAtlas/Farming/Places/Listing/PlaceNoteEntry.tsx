// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { placeNotesText } from '../placeNotesText';
import type { PlaceNoteRow } from './Listing';
import '../placeNotes.css';

export const PlaceNoteEntry = ({ row, showZone = false }: { row: PlaceNoteRow; showZone?: boolean }) => {
    const text = useTranslation(placeNotesText);
    const [copied, setCopied] = useState<boolean>();
    const { zone, x, y, note } = row.details;
    const copy = async () => {
        if (!row.wayLine) return;
        try {
            await navigator.clipboard.writeText(row.wayLine);
            setCopied(true);
        } catch {
            setCopied(false);
        }
    };

    return (
        <div className='place-notes__entry'>
            {showZone && <h6 className='place-notes__zone'>{zone}</h6>}
            <span className='place-notes__caption place-notes__caption--muted' aria-label={text.coordinates}>
                {text.x}: {x ?? ''} · {text.y}: {y ?? ''}
            </span>
            <p className='place-notes__note'>{note}</p>
            <ExportNotice audience={ExportAudience.Private} />
            <Button size='small' variant='ghost' onClick={() => void copy()} disabled={!row.wayLine}>{text.copy}</Button>
            {!row.wayLine && <span className='place-notes__caption'>{text.copyBlocked}</span>}
            {copied !== undefined && row.wayLine && <span className='place-notes__caption' role='status'>{copied ? text.copyDone : text.copyFailed}</span>}
            {copied === false && row.wayLine && <LabeledTextInput label={text.copy} value={row.wayLine} readOnly />}
        </div>
    );
};
