// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../../Design/AtlasLink';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { agendaText } from '../../agendaText';
import { useInstanceCapText } from '../useInstanceCapText';
import { InstanceExitsInWorkspace, type InstanceExitWindow } from './Exits';

export const InstanceExitWindows = ({ workspaceId }: { workspaceId: string }) => {
    const [exits] = InstanceExitsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const { instances: text } = useTranslation(agendaText);
    const format = useMessageFormat();
    const cap = useInstanceCapText();

    const labelWindow = (window: InstanceExitWindow) => {
        const { label, limits } = cap.scenario(window.rule);
        const source = window.rule.sourceUrl
            ? <AtlasLink href={window.rule.sourceUrl} target='_blank' rel='noopener noreferrer'>{label}</AtlasLink>
            : label;

        return format.parts(text.exitWindow, {
            from: format.instant(window.exitedAt),
            until: format.instant(window.endsAt),
            source,
            limits,
        });
    };

    return <QueryState
        hasData={exits.hasData}
        isAuthorized={exits.isAuthorized}
        isPerforming={exits.isPerforming}
        isReady={exits.isReady}
        isSuccess={exits.isSuccess}>
        {exits.hasData && <div className='agenda-divided'>
            <h3 className='agenda-heading agenda-heading--sub'>{text.exitWindowsTitle}</h3>
            <ul className='agenda-list'>
                {exits.data.map(entry => <li key={`${entry.characterId}:${entry.recordId}`}>
                    {format.fill(text.exitEntry, {
                        instance: entry.instance ?? text.unknownInstance,
                        character: entry.characterName,
                        entered: format.instant(entry.enteredAt),
                    })}
                    <div className='agenda-caption agenda-secondary'>
                        {entry.window ? labelWindow(entry.window) : text.exitNotObserved}
                    </div>
                </li>)}
            </ul>
        </div>}
    </QueryState>;
};
