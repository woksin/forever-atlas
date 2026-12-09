// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { gdkpText } from '../gdkpText';
import type { GdkpCashRow } from '../Listing/Listing';
import { RemoveGdkpCash } from './Removing';
import { RemoveGdkpCashButtonViewModel } from './RemoveGdkpCashButtonViewModel';
import '../../Ledger.css';

interface Props { workspaceId: string; entry: GdkpCashRow }

export const RemoveGdkpCashButton = withViewModel<RemoveGdkpCashButtonViewModel, Props>(RemoveGdkpCashButtonViewModel, ({ viewModel: removal, props: { workspaceId, entry } }) => {
    const text = useTranslation(gdkpText);
    const [command] = RemoveGdkpCash.use();
    const error = removal.feedback.errors.join(' ');

    if (!removal.confirming) return <Button size='small' variant='ghost' tone='critical' onClick={() => removal.ask()}>{text.remove}</Button>;
    return (
        <div>
            <p className='ledger-body-small'>{text.removeTitle}</p>
            <p className='ledger-caption'>{text.removeNote}</p>
            <Button autoFocus size='small' variant='ghost' disabled={removal.feedback.busy} onClick={() => removal.cancel()}>{text.cancel}</Button>
            <Button size='small' variant='ghost' tone='critical' disabled={removal.feedback.busy} onClick={() => removal.remove(command, workspaceId, entry, text.removeFailed)}>{text.remove}</Button>
            {error && <Message severity='error' text={error} />}
        </div>
    );
});
