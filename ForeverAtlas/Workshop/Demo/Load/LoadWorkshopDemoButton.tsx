// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LoadWorkshopDemo } from './Load';
import { LoadWorkshopDemoButtonViewModel } from './LoadWorkshopDemoButtonViewModel';
import { workshopText } from '../../workshopText';
import '../../workshop.css';

export interface LoadWorkshopDemoButtonProps {
    onLoaded: (workspaceId: string) => void;
}

/** Creates the synthetic workshop demo workspace and selects it. */
export const LoadWorkshopDemoButton = withViewModel<LoadWorkshopDemoButtonViewModel, LoadWorkshopDemoButtonProps>(
    LoadWorkshopDemoButtonViewModel, ({ viewModel, props: { onLoaded } }) => {
        const { demo: text } = useTranslation(workshopText);
        const [command] = LoadWorkshopDemo.use();
        return (
            <>
                <Button type='button' variant='outline' onClick={() => { void viewModel.load(command, onLoaded); }} disabled={viewModel.busy}>
                    {viewModel.busy ? text.loading : text.load}
                </Button>
                {viewModel.failed && <div className='workshop-notice'><Message severity='error' text={text.failure} /></div>}
            </>
        );
    });
