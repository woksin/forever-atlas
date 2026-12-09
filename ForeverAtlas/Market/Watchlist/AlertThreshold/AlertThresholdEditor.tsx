// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FormEvent } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { watchlistText } from '../watchlistText';
import { SetWatchlistAlertThreshold } from './AlertThreshold';
import { AlertThresholdEditorViewModel } from './AlertThresholdEditorViewModel';
import '../Watchlist.css';

export interface AlertThresholdEditorProps {
    workspaceId: string;
    marketKey: string;
    itemId: number;
    belowCopper?: number;
    aboveCopper?: number;
}

/** Sets or clears the alert band of a watched item. Prices are typed as `12g 34s 56c` or as plain copper. */
export const AlertThresholdEditor = withViewModel<AlertThresholdEditorViewModel, AlertThresholdEditorProps>(AlertThresholdEditorViewModel, ({ viewModel, props: { workspaceId, marketKey, itemId, belowCopper, aboveCopper } }) => {
    const text = useTranslation(watchlistText).threshold;
    const [command] = SetWatchlistAlertThreshold.use();
    viewModel.show(belowCopper, aboveCopper);
    const { below, above, busy, message, belowInvalid, aboveInvalid, crossed } = viewModel;

    const save = (event: FormEvent) => {
        event.preventDefault();
        return viewModel.save(command, workspaceId, marketKey, itemId, text);
    };

    return (
        <form onSubmit={save} className='watchlist-stack'>
            <p className='watchlist-hint'>{text.explanation}</p>
            <div className='watchlist-threshold'>
                <LabeledTextInput label={text.belowLabel} placeholder={text.belowPlaceholder} value={below} onChange={value => viewModel.setBelow(value)}
                    invalid={belowInvalid} help={belowInvalid ? text.invalidPrice : undefined} />
                <LabeledTextInput label={text.aboveLabel} placeholder={text.abovePlaceholder} value={above} onChange={value => viewModel.setAbove(value)}
                    invalid={aboveInvalid || crossed} help={aboveInvalid ? text.invalidPrice : crossed ? text.crossed : undefined} />
                <Button type='submit' variant='outline' disabled={busy || belowInvalid || aboveInvalid || crossed}>{busy ? text.saving : text.save}</Button>
            </div>
            {message && <Message severity={message.severity} text={message.text} />}
        </form>
    );
});
