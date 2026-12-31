// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { Message } from '@cratis/components/Display';
import { Button } from '@cratis/components/Common';
import { useBrowserOnline } from '../../../Design/useBrowserOnline';
import { useSourceAttention } from '../Registry/sourceAttention';
import { RefreshMarketData } from './Refreshing';
import { RefreshSourceButtonViewModel } from './RefreshSourceButtonViewModel';
import { useSourcesLabels } from '../useSourcesLabels';
import '../SourcesViews.css';

export interface RefreshSourceButtonProps {
    providerId: string;
    label: string;
    busyLabel?: string;
    disabled?: boolean;
    local?: boolean;
    variant?: 'contained' | 'outlined' | 'text';
}

const buttonVariants = { contained: 'solid', outlined: 'outline', text: 'ghost' } as const;

/** Loads or refreshes market data from one registered source and says what was stored. */
export const RefreshSourceButton = withViewModel<RefreshSourceButtonViewModel, RefreshSourceButtonProps>(RefreshSourceButtonViewModel, ({ viewModel, props: { providerId, label, busyLabel, disabled = false, local = false, variant = 'outlined' } }) => {
    const labels = useSourcesLabels();
    const text = labels.text.refresh;
    const online = useBrowserOnline();
    const [command] = RefreshMarketData.use();
    const { busy, message } = viewModel;
    useSourceAttention(message && message.severity !== 'success' ? 'problem' : undefined);

    return (
        <div className='sources-stack sources-stack--start'>
            <Button variant={buttonVariants[variant]} onClick={() => void viewModel.refresh(command, providerId, labels)} disabled={disabled || busy || (!online && !local)}>{busy ? (busyLabel ?? text.loading) : label}</Button>
            {message && <Message severity={message.severity} text={message.text} />}
        </div>
    );
});
