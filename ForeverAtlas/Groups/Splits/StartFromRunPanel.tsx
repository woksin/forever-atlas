import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AboutNumbers } from '../../Design/AboutNumbers';
import { FormRow } from '../../Design/FormRow';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { ItemLabel, itemName, useItemNames, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { RunsForSplits, StartGroupSplitFromRun, type SplitRun, type StartedRunSplit } from './StartingFromRun/StartingFromRun';
import { splitText } from './splitText';
import { startFromRunLabel } from './startFromRunLabel';
import '../../Agenda/agenda.css';
import type { RunSplitCommand } from './splitScreenTypes';

const localDay = (value: Date) => {
    const day = new Date(value);
    return `${day.getFullYear()}-${String(day.getMonth() + 1).padStart(2, '0')}-${String(day.getDate()).padStart(2, '0')}`;
};

const RunForm = ({ workspaceId, chosen, names, run, onStarted }: {
    workspaceId: Guid; chosen: SplitRun; names: ItemNames; run: RunSplitCommand; onStarted: (response: StartedRunSplit) => void;
}) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const id = useId();
    const [instance, setInstance] = useState(chosen.instance ?? '');
    const [date, setDate] = useState(() => localDay(chosen.enteredAt));
    const [seats, setSeats] = useState('5');
    const [ticked, setTicked] = useState<number[]>([]);
    const [start] = StartGroupSplitFromRun.use();
    const fallback = (itemId: number) => format.fill(text.item, { item: itemId });
    return <>
        <FormRow>
            <LabeledTextInput label={text.instance} value={instance} onChange={setInstance} maxLength={120} />
            <LabeledTextInput label={text.date} value={date} onChange={setDate} maxLength={10} />
            <LabeledTextInput label={text.seats} value={seats} onChange={setSeats} inputMode='numeric' />
        </FormRow>
        {chosen.items.length === 0 ? <p>{text.fromRun.noItems}</p> : <NativeCardTable aria-label={text.fromRun.items}>
            <thead><tr><th scope='col'>{text.fromRun.item}</th><th scope='col'>{text.quantity}</th></tr></thead>
            <tbody>{chosen.items.map(item => <tr key={item.itemId}>
                <th scope='row'>
                    <Checkbox label={<ItemLabel itemId={item.itemId} names={names} fallback={fallback(item.itemId)} />}
                        checked={ticked.includes(item.itemId)} disabled={!item.canAdd}
                        aria-describedby={item.canAdd ? undefined : `${id}-${item.itemId}`}
                        onChange={checked => setTicked(current => checked ? [...current, item.itemId] : current.filter(other => other !== item.itemId))} />
                    {!item.canAdd && <small id={`${id}-${item.itemId}`}>{text.fromRun.tooMany}</small>}
                </th>
                <td>{format.number(item.quantity)}</td>
            </tr>)}</tbody>
        </NativeCardTable>}
        <div>
            <Button disabled={!instance.trim() || !/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^\d+$/.test(seats) || Number(seats) < 2 || Number(seats) > 40}
                onClick={async () => {
                    let response: StartedRunSplit | undefined;
                    const succeeded = await run(async () => {
                        Object.assign(start, { workspaceId, characterId: chosen.characterId, runId: chosen.runId, instance, date,
                            seatCount: Number(seats), itemIds: ticked });
                        const outcome = await start.execute();
                        response = outcome.response;
                        return outcome;
                    });
                    // After the run, so the page is enabled again and "Open split" can take focus.
                    if (succeeded && response) onStarted(response);
                }}>{startFromRunLabel(ticked.length, text.fromRun, format.fill)}</Button>
        </div>
    </>;
};

export const StartFromRunPanel = ({ workspaceId, run, onStarted, changeToken }: {
    workspaceId: Guid; run: RunSplitCommand; onStarted: (id: Guid) => void; changeToken?: string;
}) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const [result, refresh] = RunsForSplits.use({ workspaceId });
    const { answer, rereadFailed } = usePrivatePageAnswer(result, String(workspaceId));
    useRefreshOn(changeToken, () => { void refresh({ workspaceId }); }, true);
    const names = useItemNames(workspaceId);
    const [runId, setRunId] = useState('');
    const [started, setStarted] = useState<StartedRunSplit>();
    // The workspace's split index can lag behind the start and has no change signal, so keep what the command answered.
    const [startedHere, setStartedHere] = useState<Record<string, Guid>>({});
    const splitOf = (row: SplitRun) => row.splitId ?? startedHere[row.runId];
    const runs = answer.isAuthorized ? answer.data?.runs ?? [] : [];
    const chosen = runs.find(row => row.runId === runId);
    const chosenSplit = chosen && splitOf(chosen);
    const missing = started?.missingItemIds.map(item => itemName(item, names, format.fill(text.item, { item }))).join(', ');
    return <Surface className='split-card split-run'>
        <h2 className='agenda-heading'>{text.fromRun.heading}</h2>
        <p>{text.fromRun.ownOnly}</p>
        <div role='status'>{started && <p>
            {started.alreadyStarted ? text.fromRun.repeated : text.fromRun.started}
            {missing && ` ${format.fill(started.alreadyStarted ? text.fromRun.notInPot : text.fromRun.notAdded, { items: missing })}`}
        </p>}</div>
        <PrivatePageQueryState {...answer} rereadFailed={rereadFailed} retry={() => refresh({ workspaceId })} hasData={answer.hasData}
            isEmpty={runs.length === 0} emptyMessage={text.fromRun.none}>
            <LabeledDropdown label={text.fromRun.run} value={chosen?.runId ?? ''} onChange={value => { setRunId(value); setStarted(undefined); }} options={[
                { value: '', label: text.fromRun.choose },
                ...runs.map(row => ({ value: row.runId, label: [row.instance ?? text.fromRun.unnamed, format.dateTime(row.enteredAt), row.characterName,
                    ...(splitOf(row) ? [text.fromRun.alreadySplit] : [])].join(' · ') }))
            ]} />
            {answer.data?.leftCount > runs.length && <p>{format.fill(text.fromRun.latest, { shown: runs.length, count: answer.data.leftCount })}</p>}
            {chosen && (chosenSplit ? <>
                <p>{text.fromRun.used}</p>
                <div><Button autoFocus={!!started} variant='outline' onClick={() => onStarted(chosenSplit)}>{text.fromRun.openSplit}</Button></div>
            </> : <RunForm key={chosen.runId} workspaceId={workspaceId} chosen={chosen} names={names} run={run}
                onStarted={response => { setStarted(response); setStartedHere(current => ({ ...current, [chosen.runId]: response.splitId })); onStarted(response.splitId); void refresh({ workspaceId }); }} />)}
        </PrivatePageQueryState>
        <AboutNumbers>{text.fromRun.about}</AboutNumbers>
    </Surface>;
};
