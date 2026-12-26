// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import type { SupplyDriveRow } from './Listing/Listing';
import { openListText } from './openListText';
import { supplyDriveText } from './supplyDriveText';

/** The list to copy to the group. Nothing is sent, and the choice to include names is not remembered. */
export const CopyOpenList = ({ drive, members, itemNames }: {
    drive: SupplyDriveRow; members: GroupMemberRow[]; itemNames: ReadonlyMap<number, string>;
}) => {
    const text = useTranslation(supplyDriveText);
    const language = useLocale()?.formatLocale?.startsWith('nb') ? 'nb' : 'en';
    const [withNames, setWithNames] = useState(false);
    const [copied, setCopied] = useState<{ message: string; status: string }>();
    const message = openListText({ drive, members, itemNames, language, withNames });
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(message);
            setCopied({ message, status: text.copied });
        } catch {
            setCopied({ message, status: text.copyFailed });
        }
    };
    return <div className='agenda-stack'>
        {message && <>
            <Checkbox checked={withNames} onChange={() => setWithNames(!withNames)} label={text.names} />
            <ShareableTextPreview value={message} />
        </>}
        <div><Button variant='outline' disabled={!message} onClick={() => void copy()}>{text.copy}</Button></div>
        {!message && <p className='agenda-text'>{text.nothingOpen}</p>}
        {message && copied?.message === message && <p role='status'>{copied.status}</p>}
    </div>;
};
