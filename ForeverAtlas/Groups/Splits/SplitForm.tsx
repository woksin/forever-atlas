import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { SessionsInWorkspace } from '../../Farming/Sessions/Journal/Journal';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { StartGroupSplit } from './Starting/Starting';
import { splitText } from './splitText';
import '../../Agenda/agenda.css';
import type { RunSplitCommand } from './splitScreenTypes';

export const SplitForm = ({ workspaceId, run, onStarted }: { workspaceId: Guid; run: RunSplitCommand; onStarted: (id: Guid) => void }) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [character, setCharacter] = useState('');
    const [farm, setFarm] = useState('');
    const [instance, setInstance] = useState('');
    const [date, setDate] = useState('');
    const [seats, setSeats] = useState('5');
    const [start] = StartGroupSplit.use();
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.start}</h2>
        <div className='split-fields'>
            <LabeledDropdown label={text.banker} value={character} onChange={value => { setCharacter(value); setFarm(''); }} options={[
                { value: '', label: text.chooseCharacter }, ...characters.data.filter(row => !row.isDemo).map(row => ({ value: String(row.id), label: row.name }))
            ]} />
            <LabeledTextInput label={text.instance} value={instance} onChange={setInstance} maxLength={120} />
            <LabeledTextInput label={text.date} value={date} onChange={setDate} maxLength={10} />
            <LabeledTextInput label={text.seats} value={seats} onChange={setSeats} inputMode='numeric' />
            <LabeledDropdown label={text.farm} value={farm} onChange={setFarm} disabled={!character} options={[
                { value: '', label: text.noFarm }, ...sessions.data.filter(row => !row.isSample && String(row.characterId) === character)
                    .map(row => ({ value: String(row.id), label: `${format.dateTime(row.startedAt)} · ${row.routeName ?? text.farmSession}` }))
            ]} />
            <Button disabled={!character || !instance.trim() || !/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^\d+$/.test(seats) || Number(seats) < 2 || Number(seats) > 40}
                onClick={() => run(async () => {
                    Object.assign(start, { workspaceId, characterId: Guid.parse(character), farmSessionId: farm ? Guid.parse(farm) : undefined,
                        instance, date, seatCount: Number(seats) });
                    const outcome = await start.execute();
                    if (outcome.isSuccess && outcome.response) onStarted(outcome.response);
                    return outcome;
                })}>{text.start}</Button>
        </div>
    </Surface>;
};
