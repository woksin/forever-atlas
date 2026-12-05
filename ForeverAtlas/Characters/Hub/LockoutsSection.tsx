// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ObservedLockoutsInWorkspace } from '../../Agenda/Lockouts/Observing/Observing';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Saved instances the last import observed for this character. Whether a reset has passed is decided by the Agenda, not here. */
export const LockoutsSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { lockouts: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [result] = ObservedLockoutsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const mine = result.data.find(lockouts => lockouts.id.toString() === characterId);
    const rows = [...(mine?.instances ?? [])].sort((a, b) => Number(b.locked) - Number(a.locked)).slice(0, top);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(mine?.observedAt, mine?.completeness)}
            observedAt={mine?.observedAt}
            howToImport={text.howToImport}
            link={{ to: `/agenda?character=${characterId}`, label: text.open }}>
            {rows.length === 0
                ? <Typography variant='body2'>{text.none}</Typography>
                : (
                    <HubRows label={text.ariaLabel}>
                        {rows.map(row => (
                            <li key={`${row.name}:${row.difficultyId ?? ''}`}>
                                {format.fill(text.row, { name: row.name, difficulty: row.difficulty ? format.fill(text.difficulty, { difficulty: row.difficulty }) : '', state: row.locked ? text.saved : text.notSaved, reset: row.resetsAt ? format.fill(text.resets, { time: format.instant(row.resetsAt) }) : '' })}
                            </li>
                        ))}
                    </HubRows>
                )}
            {(mine?.instances.length ?? 0) > top && <Typography variant='caption' color='text.secondary'>{format.fill(text.showing, { shown: top, total: mine?.instances.length ?? 0 })}</Typography>}
        </HubSection>
    );
};
