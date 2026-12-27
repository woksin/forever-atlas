import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ForWorkspace } from '../../Members/GroupMembersPage';
import type { SplitSeat } from '../GroupSplit';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { AssignGroupSplitSeat, RecordGroupSplitSeatTime } from './Seats';
import { splitText } from '../splitText';
import { useSplitDraft } from '../useSplitDraft';
import '../../../Agenda/agenda.css';

const Minutes = ({ seat, ids, run }: Pick<SplitSectionProps, 'ids' | 'run'> & { seat: SplitSeat }) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const { value: minutes, edit: setMinutes, saved } = useSplitDraft(String(seat.minutes));
    const [record] = RecordGroupSplitSeatTime.use();
    return <>
        <LabeledTextInput label={format.fill(text.minutes, { seat: seat.number })} value={minutes} onChange={setMinutes} inputMode='numeric' />
        <Button variant='outline' disabled={!integer(minutes, 0, 10_080) || Number(minutes) === seat.minutes} onClick={() => run(async () => {
            const submitted = Number(minutes);
            Object.assign(record, { ...ids, seat: seat.number, minutes: submitted });
            const outcome = await record.execute();
            if (outcome.isSuccess) saved(String(submitted));
            return outcome;
        })}>{text.saveMinutes}</Button>
    </>;
};

export const SplitSeats = ({ details, ids, run }: SplitSectionProps) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const [members] = ForWorkspace.use({ workspaceId: ids.workspaceId });
    const [assign] = AssignGroupSplitSeat.use();
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.seatsHeading}</h2>
        <ul className='split-list'>{details.split.seats.map(seat => {
            const selected = seat.memberId ? String(seat.memberId) : '';
            const options = (members.data?.members ?? []).filter(member => !details.split.seats.some(other => other.number !== seat.number && other.memberId &&
                String(other.memberId) === String(member.id))).map(member => ({ value: String(member.id), label: member.label }));
            if (selected && !options.some(option => option.value === selected)) options.push({ value: selected, label: text.forgotten });
            return <li className='split-seat' key={seat.number}>
                <LabeledDropdown label={format.fill(seat.number === 1 ? text.bankerSeat : text.seat, { seat: seat.number })} value={selected}
                    options={[{ value: '', label: text.seatOnly }, ...options]} onChange={value => { void run(() => {
                        Object.assign(assign, { ...ids, seat: seat.number, memberId: value ? Guid.parse(value) : undefined });
                        return assign.execute();
                    }); }} />
                <Minutes seat={seat} ids={ids} run={run} />
            </li>;
        })}</ul>
    </Surface>;
};
