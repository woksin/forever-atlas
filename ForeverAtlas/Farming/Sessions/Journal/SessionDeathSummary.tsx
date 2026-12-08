// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { DeathDescription } from '../../../Characters/Deaths/DeathDescription';
import { DeathsForCharacter } from '../../../Characters/Deaths/Observing/Observing';
import { deathLogText } from '../../../Characters/Deaths/deathLogText';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import './SessionDeathSummary.css';

type Props = { workspaceId: string; characterId: string; startedAt: Date | string; endedAt: Date | string };

export const SessionDeathSummary = ({ workspaceId, characterId, startedAt, endedAt }: Props) => {
    const text = useTranslation(deathLogText);
    const { fill, instant } = useMessageFormat();
    const [result] = DeathsForCharacter.use({ workspaceId: Guid.parse(workspaceId), characterId: Guid.parse(characterId) });
    const from = new Date(startedAt).getTime();
    const through = new Date(endedAt).getTime();
    const deaths = (result.data[0]?.records ?? []).filter(death => {
        const at = new Date(death.at).getTime();
        return at >= from && at <= through;
    });

    return (
        <div>
            <h3 className='session-death-summary__title'>{text.sessionTitle}</h3>
            <span className='session-death-summary__note'>{text.sessionNote}</span>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!deaths.length} emptyMessage={text.noSessionRecords}>
                <p className='session-death-summary__count'>{fill(text.retained, { count: deaths.length })}</p>
                <ul className='session-death-summary__list'>
                    {deaths.map(death => <li key={death.recordId}>
                        {instant(death.at)} · <DeathDescription death={death} />
                    </li>)}
                </ul>
            </QueryState>
        </div>
    );
};
