// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { todayText } from '../../todayText';
import { RestoreButton } from '../ActivityActions';
import { dismissalReasonOptions } from '../Dismissing/dismissalReasonOptions';
import { ActivityStatesInWorkspace } from './Listing';
import '../../../Agenda/agenda.css';

/** Current dismissals are workspace preferences, not followed advice or evidence of an outcome. */
export const DismissedSuggestions = ({ workspaceId, onRestored }: { workspaceId: Guid; onRestored?: () => void }) => {
    const [states] = ActivityStatesInWorkspace.use({ workspaceId });
    const { actions: text } = useTranslation(todayText);
    const reasons = dismissalReasonOptions(text.dismissalReasons);
    const dismissed = states.data.filter(state => state.isDismissed && state.dismissalReason != null);

    return <div>
        <h3 className='agenda-heading agenda-heading--sub'>{text.dismissedSuggestions}</h3>
        <QueryState isReady={states.isReady} hasData={states.hasData} isPerforming={states.isPerforming}
            isAuthorized={states.isAuthorized} isSuccess={states.isSuccess} isEmpty={dismissed.length === 0} emptyMessage={text.noDismissedSuggestions}>
            <ul>
                {dismissed.map(state => <li key={state.id.toString()}>
                    {state.dismissedSuggestionTitle || state.activityKey} — {reasons.find(reason => reason.value === state.dismissalReason)?.label ?? text.unknownDismissalReason}
                    {onRestored && <RestoreButton workspaceId={workspaceId} activityKey={state.activityKey} onChanged={onRestored} />}
                </li>)}
            </ul>
        </QueryState>
    </div>;
};
