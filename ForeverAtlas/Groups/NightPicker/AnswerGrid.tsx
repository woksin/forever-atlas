// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import { useSupplyCommand } from '../SupplyDrives/useSupplyCommand';
import { AnswerRaidNight } from './Answering/Answering';
import type { RaidNightPollRow } from './Listing/Listing';
import { nightPickerText } from './nightPickerText';
import { formatNight } from './nightSentences';
import { RaidNightAnswer } from './RaidNightAnswer';
import { WithdrawRaidNightAnswer } from './Withdrawing/Withdrawing';

/** The option for a member who has not answered. Choosing it withdraws the answer. */
const unanswered = 0;

interface AnswerGridProps {
    workspaceId: Guid;
    poll: RaidNightPollRow;
    members: GroupMemberRow[];
    choosing: boolean;
    onChoose: (date: RaidNightPollRow['dates'][number]['date']) => void;
    refresh: () => Promise<unknown>;
}

export const AnswerGrid = ({ workspaceId, poll, members, choosing, onChoose, refresh }: AnswerGridProps) => {
    const text = useTranslation(nightPickerText);
    const format = useMessageFormat();
    const [answer, setAnswer] = AnswerRaidNight.use();
    const [withdraw, setWithdraw] = WithdrawRaidNightAnswer.use();
    const { error, run } = useSupplyCommand(refresh, text.failed);
    // One answer is sent at a time without disabling the grid, so keyboard focus stays where it is.
    const queue = useRef<Promise<unknown>>(Promise.resolve());
    const waiting = useRef(0);
    // Picked answers show at once; a refused one falls back to what is recorded, and the failure stays until the next pick.
    const [picked, setPicked] = useState<Record<string, number>>({});
    const [lostAnswer, setLostAnswer] = useState(false);
    const options = [
        { value: unanswered, label: text.noAnswer },
        { value: RaidNightAnswer.yes, label: text.yes },
        { value: RaidNightAnswer.maybe, label: text.maybe },
        { value: RaidNightAnswer.no, label: text.no },
    ];
    const record = (memberId: Guid, date: RaidNightPollRow['dates'][number]['date'], value: number) => {
        const target = { workspaceId, pollId: poll.id, memberId, date };
        const cell = `${memberId}/${date}`;
        if (waiting.current++ === 0) setLostAnswer(false);
        setPicked(current => ({ ...current, [cell]: value }));
        queue.current = queue.current.then(() => run(() => {
            if (value === unanswered) {
                setWithdraw(target);
                return withdraw.execute();
            }
            setAnswer({ ...target, answer: value });
            return answer.execute();
        })).then(saved => {
            if (!saved) setLostAnswer(true);
            if (--waiting.current === 0) setPicked({});
        });
    };
    return <>
        {(error || lostAnswer) && <p role='alert'>{error || text.failed}</p>}
        <div className='groups-scroll' role='region' aria-label={text.table} tabIndex={0}>
            <table className='groups-table'>
                <thead><tr>
                    <th scope='col'>{text.member}</th>
                    {poll.dates.map(row => <th key={row.date.toString()} scope='col'>{formatNight(row.date, format.locale)}</th>)}
                </tr></thead>
                <tbody>{members.map(member => <tr key={member.id.toString()}>
                    <th scope='row'>{member.label}</th>
                    {poll.dates.map(row => <td key={row.date.toString()}>
                        <Dropdown<number | null> aria-label={format.fill(text.answerFor, { member: member.label, night: formatNight(row.date, format.locale) })}
                            value={picked[`${member.id}/${row.date}`] ?? row.answers.find(item => item.memberId.toString() === member.id.toString())?.answer ?? unanswered}
                            onChange={value => { if (value !== null) record(member.id, row.date, value); }} options={options} />
                    </td>)}
                </tr>)}</tbody>
                <tfoot><tr>
                    <th scope='row'>{text.counts}</th>
                    {poll.dates.map(row => {
                        const night = formatNight(row.date, format.locale);
                        return <td key={row.date.toString()}>
                            <div className='night-poll__counts'>{format.fill(text.count, { yes: row.yes, maybe: row.maybe, no: row.no, open: row.notAnswered })}</div>
                            {poll.chosenDate?.toString() === row.date.toString()
                                ? <strong>{text.chosen}</strong>
                                : <Button size='small' variant='outline' disabled={choosing} aria-label={format.fill(text.chooseNight, { night })}
                                    onClick={() => onChoose(row.date)}>{text.choose}</Button>}
                        </td>;
                    })}
                </tr></tfoot>
            </table>
        </div>
    </>;
};
