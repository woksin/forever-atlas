// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { Box, Stack, Typography } from '@mui/material';
import { WeeklyLockoutsInWorkspace } from '../../../Agenda/Lockouts/Matrix/Matrix';
import { useNow } from '../../../Agenda/useNow';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel, RunError } from '../../progressionShared';
import type { RaidPlan } from '../Plans/Plans';
import { raidsText } from '../raidsText';
import { formatRaidTime } from '../raidTime';
import { downloadRaidCalendar } from './downloadRaidCalendar';
import { upcomingLockoutResets } from './observedLockouts';

interface RaidCalendarPanelProps {
    workspaceId: Guid;
    isDemo: boolean;
    plans: readonly RaidPlan[];
    plansReady: boolean;
    busy: boolean;
}

const workspaceMatrix = (result: ReturnType<typeof WeeklyLockoutsInWorkspace.use>[0], workspaceKey: string) => {
    if (!result.isAuthorized || !result.isSuccess || !result.hasData || result.isPerforming) return undefined;
    return result.data?.workspaceId?.toString() === workspaceKey ? result.data : undefined;
};

const toggle = (previous: ReadonlySet<number>, instant: number, checked: boolean): ReadonlySet<number> => {
    const next = new Set(previous);
    if (checked) next.add(instant);
    else next.delete(instant);
    return next;
};

export const RaidCalendarPanel = ({ workspaceId, isDemo, plans, plansReady, busy }: RaidCalendarPanelProps) => {
    const { calendar: text } = useTranslation(raidsText);
    const format = useMessageFormat();
    const workspaceKey = workspaceId.toString();
    const [lockouts] = WeeklyLockoutsInWorkspace.use({ workspaceId });
    const now = useNow();
    const [selected, setSelected] = useState<ReadonlySet<number>>(() => new Set());
    const [failed, setFailed] = useState(false);
    const resets = upcomingLockoutResets(workspaceMatrix(lockouts, workspaceKey), now);
    const selectedResets = resets.filter(reset => selected.has(reset.at.getTime()));
    const hasReadySelection = plans.length ? plansReady : selectedResets.length > 0;

    const toggleReset = (instant: number, checked: boolean) => {
        setSelected(previous => toggle(previous, instant, checked));
        setFailed(false);
    };

    const download = () => {
        try {
            downloadRaidCalendar({ plans, resets: selectedResets.map(reset => reset.at), workspaceKey, isDemo,
                resetSummary: text.resetSummary, stamp: new Date() });
            setFailed(false);
        } catch {
            setFailed(true);
        }
    };

    return <Panel title={text.title}>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        <Typography variant='subtitle2' component='h3'>{text.resetHeading}</Typography>
        <QueryState {...lockouts} isEmpty={!resets.length} emptyMessage={text.noResets}>
            <Stack alignItems='start'>
                {resets.map(({ at, names }) => {
                    const instant = at.getTime();
                    const label = format.fill(text.includeReset, { time: formatRaidTime(at, undefined, format.locale, true), instances: names.join(', ') });
                    return <Checkbox key={instant} label={label} aria-label={label} checked={selected.has(instant)}
                        onChange={checked => toggleReset(instant, checked)} />;
                })}
            </Stack>
        </QueryState>
        <Box>
            <ExportNotice audience={ExportAudience.Private} />
            <Button variant='outline' label={text.download} disabled={busy || !hasReadySelection} onClick={download} />
        </Box>
        <RunError error={failed ? text.downloadFailed : undefined} />
    </Panel>;
};
