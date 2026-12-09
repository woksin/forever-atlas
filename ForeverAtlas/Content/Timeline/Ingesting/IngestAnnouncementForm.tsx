// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { TextInput } from '@cratis/components/Common';
import { parseUtcInput } from '../../labels';
import { contentText } from '../../contentText';
import { TimelineCommandForm, TimelineCommandTextField } from '../TimelineCommandForm';
import { TimelineUtcInput, resetTimelineUtcInput } from '../TimelineUtcInput';
import { IngestContentAnnouncement } from './Ingesting';

const dateField = 'publishedAt';

/** Manual link entry. Nothing is fetched and no article text is stored: only the link, a short key, dates and scope. */
export const IngestAnnouncementForm = () => {
    const { common, ingest } = useTranslation(contentText);

    return (
        <TimelineCommandForm<IngestContentAnnouncement> command={IngestContentAnnouncement} layout='stack' variant='solid'
            submitLabel={ingest.submit} recordingLabel={common.recording} savedLabel={ingest.saved} failure={ingest.failed}
            resetValues={{ sourceUrl: '', headlineKey: '' }} resetNativeFields={form => resetTimelineUtcInput(form, dateField)}
            prepareValues={draft => ({
                publishedAt: parseUtcInput(String(draft.get(dateField) ?? '')),
                region: String(draft.get('region') ?? '').trim() || 'Unknown',
                ruleset: String(draft.get('ruleset') ?? '').trim() || 'Unknown',
            })}>
            <p className='timeline-command-intro'>{ingest.intro}</p>
            <TimelineCommandTextField<IngestContentAnnouncement> value={command => command.sourceUrl} title={ingest.sourceLink} type='url' required />
            <TimelineCommandTextField<IngestContentAnnouncement> value={command => command.headlineKey} title={ingest.headlineKey} required maxLength={120} />
            <TimelineUtcInput name={dateField} title={ingest.publishedAt} />
            {/* Scope remains as typed in the form; only the submitted command gets normalized values. */}
            <div className='timeline-command-scope'>
                <label className='timeline-command-field'>
                    <span className='timeline-command-label'>{ingest.region}</span>
                    <TextInput name='region' placeholder={common.unknown} className='timeline-command-text-input' />
                </label>
                <label className='timeline-command-field'>
                    <span className='timeline-command-label'>{ingest.ruleset}</span>
                    <TextInput name='ruleset' placeholder={common.unknown} className='timeline-command-text-input' />
                </label>
            </div>
        </TimelineCommandForm>
    );
};
