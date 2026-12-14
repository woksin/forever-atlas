// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { LoadDemoWorkspace } from './Demo';
import { LoadDemoViewModel } from './LoadDemoViewModel';
import { accountsText } from '../../accountsText';
import './LoadDemoButton.css';

export interface LoadDemoButtonProps {
    onLoaded: (workspaceId: string) => void;
    /** Replaces the default button label. */
    label?: string;
}

export const LoadDemoButton = withViewModel<LoadDemoViewModel, LoadDemoButtonProps>(LoadDemoViewModel, ({ viewModel, props: { onLoaded, label } }) => {
    const { demo: text } = useTranslation(accountsText);
    const [command] = LoadDemoWorkspace.use();
    const { busy, failed } = viewModel;
    const load = () => viewModel.load(command, onLoaded);

    return (
        <>
            <Button onClick={load} disabled={busy}>{busy ? text.loading : label ?? text.load}</Button>
            {failed && <div role='alert' className='load-demo-button__failure'><Message severity='error' text={text.failure} live={false} /></div>}
        </>
    );
});
