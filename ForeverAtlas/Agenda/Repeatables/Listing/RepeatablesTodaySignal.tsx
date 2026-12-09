// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { repeatablesText } from '../repeatablesText';
import { RepeatableQuestState } from './RepeatableQuestState';
import { RepeatablesInWorkspace } from './Listing';

export const RepeatablesTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(repeatablesText);
    const format = useMessageFormat();
    const [result] = RepeatablesInWorkspace.use({ workspaceId });
    if (!result.isSuccess || !result.hasData) return null;
    const quests = result.data.flatMap(alt => alt.quests);
    const owed = quests.filter(quest => quest.state === RepeatableQuestState.owed || quest.state === RepeatableQuestState.owedByAssumedFlag);
    const observed = owed.filter(quest => quest.state === RepeatableQuestState.owed && !quest.reading.cadenceAssumed).length;
    const assumed = owed.length - observed;
    if (observed + assumed === 0) return null;
    return (
        <div role='alert'>
            <Message severity='info' live={false}>
                {format.fill(text.owedSummary, { observed, assumed })}{' '}
                <AtlasLink to={`/agenda/repeatables?workspace=${workspaceId}`}>{text.title}</AtlasLink>
            </Message>
        </div>
    );
};
