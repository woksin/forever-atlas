// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { contentText } from '../../contentText';
import { LoadContentFixture } from './Loading';
import { LoadContentFixtureViewModel } from './LoadContentFixtureViewModel';
import './LoadContentFixtureButton.css';

/** Loads the synthetic content timeline. Safe to press again: only missing fixture rows are added. */
export const LoadContentFixtureButton = withViewModel<LoadContentFixtureViewModel>(LoadContentFixtureViewModel, ({ viewModel }) => {
    const { fixtureButton } = useTranslation(contentText);
    const [command] = LoadContentFixture.use();

    return (
        <div>
            <Button type='button' variant='outline' onClick={() => viewModel.load(command, fixtureButton.failed)} disabled={viewModel.busy}
                label={viewModel.busy ? fixtureButton.loading : fixtureButton.load} />
            {viewModel.error && <Message severity='error' className='load-content-fixture-error' text={viewModel.error} />}
        </div>
    );
});
