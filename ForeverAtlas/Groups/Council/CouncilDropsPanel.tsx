import { useId, useRef, useState, type CSSProperties, type FormEvent, type KeyboardEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { addCouncilDrops, clearCouncilDrops, maxCouncilDrops, nextCouncilDrop, openCouncilDrop, skipCouncilDrop, type CouncilDrops } from './Board/councilDrops';
import { councilText } from './councilText';
import '../../Design/LabeledField.css';

const maxNamedTexts = 10;
const maxNamedLength = 80;
const shorten = (text: string) => text.length > maxNamedLength ? `${text.slice(0, maxNamedLength)}…` : text;

const submitOnEnter = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key !== 'Enter' || event.shiftKey || event.nativeEvent.isComposing) return;
    event.preventDefault();
    event.currentTarget.form?.requestSubmit();
};

const DropList = ({ queue, change, clear }: { queue: CouncilDrops; change: (queue: CouncilDrops) => void; clear: () => void }) => {
    const text = useTranslation(councilText);
    const headingId = useId();
    const next = nextCouncilDrop(queue);
    const canSkip = queue.drops.some(drop => drop.key === queue.currentKey && drop.status === 'open');
    const labels = { open: text.dropOpen, decided: text.dropDecided, skipped: text.dropSkipped };
    // The buttons use aria-disabled so that keyboard focus stays on one that has just become unavailable.
    return <section className='agenda-stack' aria-labelledby={headingId}>
        <h2 id={headingId} className='agenda-heading'>{text.drops}</h2>
        <ol className='groups-drops'>{queue.drops.map((drop, position) => <li key={drop.key}>
            <Button variant='outline' aria-current={drop.key === queue.currentKey ? 'true' : undefined} onClick={() => change(openCouncilDrop(queue, drop.key))}>
                {`${position + 1}. #${drop.itemId} · ${labels[drop.status]}`}
            </Button>
        </li>)}</ol>
        <div className='groups-actions'>
            <Button variant='solid' aria-disabled={!next} onClick={() => { if (next) change(openCouncilDrop(queue, next.key)); }}>{text.nextDrop}</Button>
            <Button variant='outline' aria-disabled={!canSkip} onClick={() => change(skipCouncilDrop(queue))}>{text.skipDrop}</Button>
            <Button variant='ghost' onClick={clear}>{text.clearDrops}</Button>
        </div>
    </section>;
};

const DropStatus = ({ queue: { drops, currentKey } }: { queue: CouncilDrops }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const index = drops.findIndex(drop => drop.key === currentKey);
    const labels = { open: text.dropOpen, decided: text.dropDecided, skipped: text.dropSkipped };
    return <div role='status'>{drops.length > 1 && index >= 0 && <p>{format.fill(text.dropStatus, { position: index + 1, total: drops.length,
        item: `#${drops[index].itemId}`, status: labels[drops[index].status], open: drops.filter(drop => drop.status === 'open').length })}</p>}</div>;
};

/** The item input, and the list of drops once there is more than one. Nothing here is saved. */
export const CouncilDropsPanel = ({ ready, queue, change }: { ready: boolean; queue: CouncilDrops; change: (queue: CouncilDrops) => void }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const id = useId();
    const input = useRef<HTMLTextAreaElement>(null);
    const [itemText, setItemText] = useState('');
    const [problems, setProblems] = useState<string[]>([]);
    // Once used, stay in place while another item loads, so keyboard focus is not lost.
    if (!ready && queue.nextKey === 1) return null;

    const nameTexts = (unread: string[]) => {
        const names = unread.slice(0, maxNamedTexts).map(entry => format.fill(text.quoted, { text: shorten(entry) }));
        return [...names, ...(unread.length > maxNamedTexts ? ['…'] : [])].join(', ');
    };
    const add = (event: FormEvent) => {
        event.preventDefault();
        if (!itemText.trim()) { setProblems([text.invalidItem]); return; }
        const { queue: added, unread, overLimit } = addCouncilDrops(queue, itemText);
        setProblems([
            ...(unread.length ? [format.fill(text.unreadItems, { names: nameTexts(unread) })] : []),
            ...(overLimit.length ? [format.fill(text.tooManyDrops, { max: maxCouncilDrops, count: overLimit.length })] : []),
        ]);
        // What was not added stays in the box to be corrected; the last line break keeps the next paste apart from it.
        const remaining = [...unread, ...overLimit];
        setItemText(remaining.length ? `${remaining.join('\n')}\n` : '');
        change(added);
    };
    const clear = () => {
        change(clearCouncilDrops(queue));
        input.current?.focus();
    };
    return <div className='agenda-stack'>
        <form className='groups-actions' onSubmit={add}>
            <div className='labeled-field' data-kind='text' style={{ '--labeled-field-width': '320px' } as CSSProperties}>
                <label htmlFor={`${id}-items`}>{text.pickItem}</label>
                <TextArea ref={input} id={`${id}-items`} className='groups-drops-input' rows={itemText.includes('\n') ? 3 : 1} value={itemText}
                    invalid={problems.length > 0} aria-describedby={problems.length ? `${id}-problems` : undefined}
                    onChange={setItemText} onKeyDown={submitOnEnter} />
            </div>
            <Button type='submit' variant='outline'>{text.show}</Button>
        </form>
        {problems.length > 0 && <div role='alert' id={`${id}-problems`} className='agenda-wrap'>{problems.map(problem => <p key={problem}>{problem}</p>)}</div>}
        <DropStatus queue={queue} />
        {queue.drops.length > 1 && <DropList queue={queue} change={change} clear={clear} />}
    </div>;
};
