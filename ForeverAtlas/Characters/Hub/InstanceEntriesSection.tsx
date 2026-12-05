// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { HourlyCapInWorkspace, InstanceCapSummary } from '../../Agenda/Instances';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Instance entries the player logged by hand in the last hour. The game does not report entries, so this is never imported. */
export const InstanceEntriesSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { entries: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const cap = result.data[0];
    const mine = (cap?.entriesInWindow ?? []).filter(entry => entry.characterId.toString() === characterId);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={mine.length > 0 ? 'fresh' : 'none'}
            observedAt={mine[0]?.enteredAt}
            howToImport={text.howToImport}
            link={{ to: `/agenda?character=${characterId}`, label: text.open }}>
            {cap && <>
                <Typography variant='body2'>{format.fill(text.summary, { used: cap.entriesInLastHour, mine: mine.length })}</Typography>
                <InstanceCapSummary estimate={cap.estimate} />
            </>}
            <HubRows label={text.ariaLabel}>
                {mine.slice(0, top).map(entry => <li key={`${entry.instance}:${entry.enteredAt.toString()}`}>{format.fill(text.row, { instance: entry.instance, time: format.instant(entry.enteredAt) })}</li>)}
            </HubRows>
        </HubSection>
    );
};
