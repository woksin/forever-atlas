// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { plannedRunDateParameter } from '../../Agenda/RunRoster/usePlannedRunDate';
import { AtlasLink } from '../../Design/AtlasLink';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../../Security/localSession';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import { useSupplyCommand } from '../SupplyDrives/useSupplyCommand';
import { AnswerGrid } from './AnswerGrid';
import { ChooseRaidNight } from './Choosing/Choosing';
import { CopyQuestion } from './CopyQuestion';
import type { RaidNightPollRow } from './Listing/Listing';
import { nightPickerText } from './nightPickerText';
import { formatNight, headline, questionText } from './nightSentences';
import { RemoveRaidNightPoll } from './Removing/Removing';

export const RaidNightPollCard = ({ workspaceId, poll, members, refresh }: {
    workspaceId: Guid; poll: RaidNightPollRow; members: GroupMemberRow[]; refresh: () => Promise<unknown>;
}) => {
    const text = useTranslation(nightPickerText);
    const format = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const [choose, setChoose] = ChooseRaidNight.use();
    const [remove, setRemove] = RemoveRaidNightPoll.use();
    const { busy, error, run } = useSupplyCommand(refresh, text.failed);
    const nights = poll.dates.map(row => row.date);
    const short = { day: 'numeric', month: 'short' } as const;
    const chooseNight = (date: (typeof nights)[number]) => {
        setChoose({ workspaceId, pollId: poll.id, date });
        void run(() => choose.execute());
    };
    const removePoll = async () => {
        if (await confirm(text.confirmRemoveTitle, text.confirmRemove, DialogButtons.YesNo) !== DialogResult.Yes) return;
        setRemove({ workspaceId, pollId: poll.id });
        await run(() => remove.execute());
    };
    // The run roster form is only offered to a local session.
    const canPlanRun = hasDirectLoopbackSession() || hasHostCodeSession();
    return <Surface className='agenda-panel night-poll'>
        <h2 className='agenda-heading'>{format.fill(text.pollTitle, {
            from: formatNight(nights[0], format.locale, short), to: formatNight(nights[nights.length - 1], format.locale, short),
        })}</h2>
        <p className='agenda-text'><strong>{headline(poll, format.locale)}</strong></p>
        {poll.chosenDate && <p className='agenda-text'>
            {format.fill(text.chosenNight, { night: formatNight(poll.chosenDate, format.locale) })}
            {canPlanRun && <>{' · '}<AtlasLink to={`/agenda/events?workspace=${workspaceId}&${plannedRunDateParameter}=${poll.chosenDate}`}>{text.planRun}</AtlasLink></>}
            {' · '}<AtlasLink to={`/groups/supply-drive?workspace=${workspaceId}&${plannedRunDateParameter}=${poll.chosenDate}`}>{text.startSupplyDrive}</AtlasLink>
        </p>}
        <AnswerGrid workspaceId={workspaceId} poll={poll} members={members} choosing={busy} onChoose={chooseNight} refresh={refresh} />
        <CopyQuestion question={questionText(nights, format.locale)} />
        <div><Button variant='ghost' disabled={busy} onClick={() => void removePoll()}>{text.remove}</Button></div>
        {error && <p role='alert'>{error}</p>}
    </Surface>;
};
