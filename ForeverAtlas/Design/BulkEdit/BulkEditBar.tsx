// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { BulkSelection } from './bulkEdit';
import { bulkEditText } from './bulkEditText';
import './BulkEdit.css';

/** Selects the shown rows and displays the actions available for the current selection. */
export const BulkEditBar = ({ count, selection, shown, children }: { count: number; selection: BulkSelection; shown: readonly string[]; children: ReactNode }) => {
    const text = useTranslation(bulkEditText);
    const { fill } = useMessageFormat();
    if (shown.length === 0) return null;
    return (
        <Surface as='section' aria-label={text.barLabel} className='bulk-edit-bar'>
            <Button size='small' variant='ghost' label={text.chooseAllShown} onClick={() => selection.select(shown)} disabled={shown.every(selection.has)} />
            {count > 0 && <>
                <p role='status' className='bulk-edit-bar__count'>{fill(text.selected, { count })}</p>
                {children}
                <Button size='small' variant='ghost' label={text.clear} onClick={selection.clear} />
            </>}
        </Surface>
    );
};
