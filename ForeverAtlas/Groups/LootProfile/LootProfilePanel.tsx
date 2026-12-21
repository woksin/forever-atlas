import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import type { Guid } from '@cratis/fundamentals';
import { lootProfileSections, previewLootProfile, saveLootProfile } from './lootProfileApi';
import type { LootProfileSelection } from './lootProfileApi';
import { lootProfileText } from './lootProfileText';

interface LootProfileProps {
    workspaceId: Guid;
    characterId: Guid;
}

const defaults: LootProfileSelection = {
    identity: false, equipped: false, targets: false, upgradeDeltas: false,
    simDelta: false, wins: false, attendance: false, validity: true,
};

const maximumValidityDays = 90;

const utcDay = (daysFromToday = 0) => {
    const date = new Date();
    date.setUTCDate(date.getUTCDate() + daysFromToday);
    return date.toISOString().slice(0, 10);
};

const validSelection = (selection: LootProfileSelection, date: string, weeks: number, delta: number | null) =>
    Object.values(selection).some(Boolean) && (!selection.validity || (date >= utcDay() && date <= utcDay(maximumValidityDays))) &&
    (!selection.wins || validLookback(weeks)) && (!selection.simDelta || validSimDelta(delta));

const validLookback = (weeks: number) => Number.isInteger(weeks) && weeks >= 1 && weeks <= 12;
const validSimDelta = (delta: number | null) => delta !== null && Number.isFinite(delta) && Math.abs(delta) <= 1_000_000_000;

const LootProfileDialog = ({ workspaceId, characterId, onClose }: LootProfileProps & { onClose: () => void }) => {
    const text = useTranslation(lootProfileText);
    const [selection, setSelection] = useState(defaults);
    const [validUntil, setValidUntil] = useState(() => utcDay(14));
    const [winsWeeks, setWinsWeeks] = useState('4');
    const [simDelta, setSimDelta] = useState('');
    const [json, setJson] = useState<string>();
    const [error, setError] = useState<string>();
    const [busy, setBusy] = useState(false);
    const pending = useRef<AbortController | undefined>(undefined);
    useEffect(() => () => pending.current?.abort(), []);

    const weeks = Number(winsWeeks);
    const delta = simDelta === '' ? null : Number(simDelta);
    const valid = validSelection(selection, validUntil, weeks, delta);

    const preview = async () => {
        if (!valid || pending.current) return;
        const request = new AbortController();
        pending.current = request;
        setError(undefined);
        setBusy(true);
        try {
            const file = await previewLootProfile({ workspaceId: workspaceId.toString(), characterId: characterId.toString(),
                selection, simDelta: delta, validUntil, winsWeeks: weeks }, request.signal);
            if (!request.signal.aborted) setJson(file);
        } catch {
            if (!request.signal.aborted) setError(text.failed);
        } finally {
            pending.current = undefined;
            if (!request.signal.aborted) setBusy(false);
        }
    };

    const download = () => {
        if (!json) return;
        try {
            saveLootProfile(json);
            onClose();
        } catch {
            setError(text.saveFailed);
        }
    };

    return <Dialog title={text.title} buttons={null} dismissable initialFocus={DialogInitialFocus.Content}
        closeAriaLabel={text.cancel} onClose={onClose}>
        <p>{text.warning}</p>
        {json === undefined ? <>
            <p>{text.choose}</p>
            {lootProfileSections.map(section => <div key={section}>
                <Checkbox label={text.sections[section]} checked={selection[section]} disabled={busy}
                    onChange={checked => setSelection(current => ({ ...current, [section]: checked }))} />
            </div>)}
            {selection.wins && <div>
                <label>{text.winsWeeks} <input disabled={busy} type='number' min={1} max={12} step={1} value={winsWeeks}
                    onChange={event => setWinsWeeks(event.target.value)} /></label>
                <p>{text.winsNote}</p>
            </div>}
            {selection.simDelta && <div>
                <label>{text.simDelta} <input disabled={busy} type='number' step='any' min={-1_000_000_000} max={1_000_000_000} value={simDelta}
                    onChange={event => setSimDelta(event.target.value)} /></label>
            </div>}
            {selection.validity && <div>
                <label>{text.validUntil} <input disabled={busy} type='date' min={utcDay()} max={utcDay(maximumValidityDays)} value={validUntil}
                    onChange={event => setValidUntil(event.target.value)} /></label>
            </div>}
            {busy && <p role='status'>{text.preparing}</p>}
        </> : <>
            <p>{text.previewNote}</p>
            <pre style={{ maxHeight: '40vh', overflow: 'auto', whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{json}</pre>
        </>}
        {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
        <div>
            <Button variant='ghost' label={json === undefined ? text.cancel : text.back} onClick={json === undefined ? onClose : () => { setJson(undefined); setError(undefined); }} />
            {json === undefined
                ? <Button label={text.preview} disabled={!valid || busy} onClick={preview} />
                : <Button label={text.download} onClick={download} />}
        </div>
    </Dialog>;
};

const LootProfileEntry = (props: LootProfileProps) => {
    const text = useTranslation(lootProfileText);
    const [open, setOpen] = useState(false);
    return <>
        <Button size='small' variant='outline' label={text.title} onClick={() => setOpen(true)} />
        {open && <LootProfileDialog {...props} onClose={() => setOpen(false)} />}
    </>;
};

interface LootProfileEntryProps {
    workspace: { id: Guid; isDemo: boolean };
    character: { id: Guid; isDemo: boolean; retiredAt?: Date };
}

export const LootProfilePanel = ({ workspace, character }: LootProfileEntryProps) => {
    if (workspace.isDemo) return null;
    if (character.isDemo || character.retiredAt != null) return null;
    return <LootProfileEntry key={`${workspace.id}-${character.id}`} workspaceId={workspace.id} characterId={character.id} />;
};
