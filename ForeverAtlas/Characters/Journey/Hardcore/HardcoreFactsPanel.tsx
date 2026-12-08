// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { ReactNode } from 'react';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatPlayed } from '../../../Progression/Leveling/formatPlayed';
import { levelingText } from '../../../Progression/Leveling/levelingText';
import { PlayedTimeForCharacter } from '../../../Progression/Leveling/PlayedTime/PlayedTime';
import type { CharacterDetail } from '../../Roster/Detail/Detail';
import { hardcoreText } from './hardcoreText';
import './HardcoreFactsPanel.css';

interface Props {
    characterId: Guid;
    workspaceId: Guid;
    identity: Pick<CharacterDetail, 'level' | 'clientBuild'>;
    children: ReactNode;
}

export const HardcoreFactsPanel = ({ characterId, workspaceId, identity, children }: Props) => {
    const text = useTranslation(hardcoreText);
    const { played } = useTranslation(levelingText);
    const format = useMessageFormat();
    const [result] = PlayedTimeForCharacter.use({ workspaceId, characterId });
    const snapshots = result.data.find(row => row.id.toString() === characterId.toString() && row.workspaceId.toString() === workspaceId.toString())?.snapshots ?? [];
    const latest = [...snapshots].reverse().find(snapshot => snapshot.totalPlayedSeconds != null);
    const { level, clientBuild } = identity;
    const active = clientBuild?.hardcoreActive;
    return <section className='hardcore-facts'>
        <h3 className='hardcore-facts__heading'>{text.title}</h3>
        <p className='hardcore-facts__line hardcore-facts__line--secondary'>{text.notice}</p>
        <p className='hardcore-facts__line'>{format.fill(text.flag, { value: active == null ? text.unknown : active ? text.active : text.inactive })}
            {active != null && clientBuild?.observedAt && ` · ${formatRelative(clientBuild.observedAt, undefined, format.locale)}`}
        </p>
        <p className='hardcore-facts__line'>{format.fill(text.level, { value: level ?? text.unknown })}</p>
        <QueryState {...result} hasData={result.hasData}>
            <p className='hardcore-facts__line'>{format.fill(text.playedTime, { value: formatPlayed(latest?.totalPlayedSeconds, played) })}
                {latest?.at && ` · ${formatRelative(latest.at, undefined, format.locale)}`}
            </p>
        </QueryState>
        {children}
    </section>;
};
