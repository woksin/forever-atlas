// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { defaultAgeHours, evidenceSources } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspaceSettingsText } from '../../workspaceSettingsText';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { EvidenceAgeLimitsPanelViewModel } from './EvidenceAgeLimitsPanelViewModel';
import { EvidenceAgeLimitsInWorkspace, SetEvidenceAgeLimits } from './Preferences';
import './EvidenceAgeLimitsPanel.css';

export const EvidenceAgeLimitsPanel = withViewModel<EvidenceAgeLimitsPanelViewModel, { workspaceId: Guid }>(EvidenceAgeLimitsPanelViewModel, ({ viewModel: panel, props: { workspaceId } }) => {
    const { age: text } = useTranslation(workspaceSettingsText);
    const format = useMessageFormat();
    const [query] = EvidenceAgeLimitsInWorkspace.use({ workspaceId });
    const [command] = SetEvidenceAgeLimits.use();
    const initial = query.data[0]?.limits ?? defaultAgeHours;
    useEffect(() => panel.load(initial), [panel, initial]);

    return <QueryState {...query} hasData={query.hasData} isEmpty={false}>
        <form className='evidence-age-limits' onSubmit={event => {
            event.preventDefault();
            void panel.submit(command, workspaceId, text.saveFailed);
        }}>
            <p className='evidence-age-limits__intro'>{text.intro}</p>
            {evidenceSources.map(source => <LabeledTextInput key={source} label={text[source]} value={panel.draft[source] ?? ''}
                onChange={value => panel.set(source, value)}
                help={format.fill(text.range, { hours: defaultAgeHours[source], max: 2 * defaultAgeHours[source] })}
                inputMode='numeric' />)}
            <div className='evidence-age-limits__actions'>
                <Button type='submit' variant='outline' disabled={panel.busy || !panel.isValid} label={text.save} />
                <Button disabled={panel.busy} variant='ghost' onClick={() => void panel.save(defaultAgeHours, command, workspaceId, text.saveFailed)} label={text.reset} />
            </div>
            {panel.error && <Message severity='error' text={panel.error} />}
        </form>
    </QueryState>;
});
