import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { SessionsInWorkspace } from '../../Farming/Sessions/Journal/Journal';
import { StartGroupSplit } from './Starting/Starting';
import type { RunSplitCommand } from './splitScreenTypes';

export const SplitForm = ({ workspaceId, run, onStarted }: { workspaceId: Guid; run: RunSplitCommand; onStarted: (id: Guid) => void }) => {
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [character, setCharacter] = useState('');
    const [farm, setFarm] = useState('');
    const [instance, setInstance] = useState('');
    const [date, setDate] = useState('');
    const [seats, setSeats] = useState('5');
    const [start] = StartGroupSplit.use();
    return <Surface className='split-card'>
        <h2>Start split</h2>
        <div className='split-fields'>
            <LabeledDropdown label='Banker character' value={character} onChange={value => { setCharacter(value); setFarm(''); }} options={[
                { value: '', label: 'Choose character' }, ...characters.data.filter(row => !row.isDemo).map(row => ({ value: String(row.id), label: row.name }))
            ]} />
            <LabeledTextInput label='Instance' value={instance} onChange={setInstance} maxLength={120} />
            <LabeledTextInput label='Date (YYYY-MM-DD)' value={date} onChange={setDate} maxLength={10} />
            <LabeledTextInput label='Seats (2–40)' value={seats} onChange={setSeats} inputMode='numeric' />
            <LabeledDropdown label='Farm session (optional)' value={farm} onChange={setFarm} disabled={!character} options={[
                { value: '', label: 'No farm session' }, ...sessions.data.filter(row => !row.isSample && String(row.characterId) === character)
                    .map(row => ({ value: String(row.id), label: `${new Date(row.startedAt).toLocaleString()} · ${row.routeName ?? 'Farm session'}` }))
            ]} />
            <Button disabled={!character || !instance.trim() || !/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^\d+$/.test(seats) || Number(seats) < 2 || Number(seats) > 40}
                onClick={() => run(async () => {
                    Object.assign(start, { workspaceId, characterId: Guid.parse(character), farmSessionId: farm ? Guid.parse(farm) : undefined,
                        instance, date, seatCount: Number(seats) });
                    const outcome = await start.execute();
                    if (outcome.isSuccess && outcome.response) onStarted(outcome.response);
                    return outcome;
                })}>Start split</Button>
        </div>
    </Surface>;
};
