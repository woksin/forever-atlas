import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { ForWorkspace } from '../../Members/GroupMembersPage';
import type { SplitSeat } from '../GroupSplit';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { AssignGroupSplitSeat, RecordGroupSplitSeatTime } from './Seats';

const Minutes = ({ seat, ids, run }: Pick<SplitSectionProps, 'ids' | 'run'> & { seat: SplitSeat }) => {
    const [minutes, setMinutes] = useState(String(seat.minutes));
    const [record] = RecordGroupSplitSeatTime.use();
    return <>
        <LabeledTextInput label={`Seat ${seat.number} minutes present`} value={minutes} onChange={setMinutes} inputMode='numeric' />
        <Button variant='outline' disabled={!integer(minutes, 0, 10_080) || Number(minutes) === seat.minutes} onClick={() => run(() => {
            Object.assign(record, { ...ids, seat: seat.number, minutes: Number(minutes) });
            return record.execute();
        })}>Save minutes</Button>
    </>;
};

export const SplitSeats = ({ details, ids, run }: SplitSectionProps) => {
    const [members] = ForWorkspace.use({ workspaceId: ids.workspaceId });
    const [assign] = AssignGroupSplitSeat.use();
    return <Surface className='split-card'>
        <h2>Seats and time present</h2>
        <ul className='split-list'>{details.split.seats.map(seat => {
            const selected = seat.memberId ? String(seat.memberId) : '';
            const options = (members.data.members ?? []).filter(member => !details.split.seats.some(other => other.number !== seat.number && other.memberId &&
                String(other.memberId) === String(member.id))).map(member => ({ value: String(member.id), label: member.label }));
            if (selected && !options.some(option => option.value === selected)) options.push({ value: selected, label: 'Forgotten member' });
            return <li className='split-fields' key={seat.number}>
                <LabeledDropdown label={`Seat ${seat.number}${seat.number === 1 ? ' (banker)' : ''}`} value={selected}
                    options={[{ value: '', label: 'Seat number only' }, ...options]} onChange={value => { void run(() => {
                        Object.assign(assign, { ...ids, seat: seat.number, memberId: value ? Guid.parse(value) : undefined });
                        return assign.execute();
                    }); }} />
                <Minutes key={seat.minutes} seat={seat} ids={ids} run={run} />
            </li>;
        })}</ul>
    </Surface>;
};
