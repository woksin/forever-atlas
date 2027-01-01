// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { useBreakpointDown } from '../../../Design/useMediaQuery';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { agendaText } from '../../agendaText';
import { useInstanceCapText } from '../useInstanceCapText';
import type { InstanceExitsInWorkspace, InstanceExitWindow } from './Exits';

export const InstanceExitWindows = ({ exits }: { exits: ReturnType<typeof InstanceExitsInWorkspace.use>[0] }) => {
    const mobile = useBreakpointDown('sm');
    const rows = useRowWindow(exits.data, 3);
    const { instances: text } = useTranslation(agendaText);
    const format = useMessageFormat();
    const cap = useInstanceCapText();

    const labelWindow = (window: InstanceExitWindow) => {
        return format.fill(text.exitWindow, {
            from: format.instant(window.exitedAt),
            until: format.instant(window.endsAt),
            source: cap.scenario(window.rule).label,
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
                {(mobile ? rows.shown : exits.data).map(entry => <li key={`${entry.characterId}:${entry.recordId}`}>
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
            {mobile && <RowWindowFooter rows={rows} />}
        </div>}
    </QueryState>;
};
