import { useState, type FormEvent, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GearTargetHorizon } from '../../Progression/Gear/Targets/GearTargetHorizon';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CouncilDecisionEditor } from '../LootRules/LootRulesPanel';
import { LootClause } from '../LootRules/LootClause';
import { LootReset } from '../LootRules/LootReset';
import { LootRole } from '../LootRules/LootRole';
import { LootTemplate } from '../LootRules/LootTemplate';
import { UnreservedLoot } from '../LootRules/UnreservedLoot';
import { ForItem, type CouncilBoard, type CouncilCandidate, type CouncilItem } from './Board/CouncilBoard';
import { orderCouncil, readCouncilItem, type CouncilInput, type CouncilInputs } from './Board/councilOrder';
import { ImportCouncilProfile } from './Importing/Importing';
import { ForgetCouncilProfiles } from './Forgetting/Forgetting';
import { councilText } from './councilText';
import '../../Agenda/agenda.css';

const defaultRaid = Guid.parse('00000000-0000-0000-0000-000000000000');
const maxBytes = 256 * 1024;
type Text = ReturnType<typeof councilText.forLocale>;

const CandidateInputs = ({ rules, row, value, change, include, toggle }: {
    rules: CouncilBoard['rules']; row: CouncilCandidate; value: CouncilInput; change: (input: CouncilInput) => void; include: boolean; toggle: () => void;
}) => {
    const text = useTranslation(councilText);
    const readBoolean = (input: string) => input === '' ? undefined : input === 'yes';
    const boolValue = (input: boolean | undefined) => input === undefined ? '' : input ? 'yes' : 'no';
    const mainSpec = rules?.template === LootTemplate.mainSpecPlusOne ||
        (rules?.template === LootTemplate.softReserve && rules.unreserved === UnreservedLoot.mainSpecThenOffSpec);
    return <div className='agenda-stack'>
        {mainSpec && <label>{text.mainSpec} <select value={boolValue(value.mainSpec)} onChange={event => change({ ...value, mainSpec: readBoolean(event.target.value) })}>
            <option value=''>{text.choose}</option><option value='yes'>{text.ms}</option><option value='no'>{text.os}</option>
        </select></label>}
        {rules?.template === LootTemplate.mainSpecPlusOne && <span>{text.plusOne}: {row.plusOne} · {text.written}</span>}
        {rules?.template === LootTemplate.softReserve && <label>{text.reserved} <select value={boolValue(value.reserved)} onChange={event => change({ ...value, reserved: readBoolean(event.target.value) })}>
            <option value=''>{text.choose}</option><option value='yes'>{text.yes}</option><option value='no'>{text.no}</option>
        </select></label>}
        {rules?.template === LootTemplate.priorityList && <>
            <label>{text.seat} <input type='number' min={0} max={40} value={value.seat ?? ''} onChange={event => {
                const seat = event.target.valueAsNumber;
                change({ ...value, seat: Number.isInteger(seat) && seat >= 0 && seat <= 40 ? seat : undefined });
            }} /></label>
            <label>{text.role} <select value={value.role ?? ''} onChange={event => change({ ...value, role: event.target.value === '' ? undefined : Number(event.target.value) })}>
                <option value=''>{text.choose}</option><option value={LootRole.none}>{text.noRole}</option><option value={LootRole.tank}>{text.tank}</option>
                <option value={LootRole.healer}>{text.healer}</option><option value={LootRole.damage}>{text.damage}</option>
            </select></label>
        </>}
        {rules?.criteria.includes(LootClause.raidImpact) && <label>{text.impact} <input type='number' step='any' value={value.impact ?? ''}
            onChange={event => change({ ...value, impact: Number.isFinite(event.target.valueAsNumber) ? event.target.valueAsNumber : undefined })} /></label>}
        <label><input type='checkbox' checked={include} onChange={toggle} /> {text.include}</label>
    </div>;
};

const sortLabel = (rules: CouncilBoard['rules'], text: Text): string | undefined => {
    switch (rules?.template) {
        case LootTemplate.council: {
            const criteria: Partial<Record<LootClause, string>> = {
                [LootClause.raidImpact]: text.impact, [LootClause.bestInSlot]: `${text.bis} / ${text.longevity}`, [LootClause.upgradeSize]: text.upgrade,
                [LootClause.attendance]: text.attendance, [LootClause.recentWins]: text.wins,
            };
            return rules.criteria.map(clause => criteria[clause]).filter(Boolean).join(' → ');
        }
        case LootTemplate.mainSpecPlusOne: return `${text.mainSpec} → ${text.plusOne}`;
        case LootTemplate.softReserve: return rules.unreserved === UnreservedLoot.mainSpecThenOffSpec ? `${text.reserved} → ${text.mainSpec}` : text.reserved;
        case LootTemplate.priorityList: return text.priority;
    }
};

const CandidateRow = ({ row, children }: { row: CouncilCandidate; children?: ReactNode }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const { status } = row;
    const age = format.fill(text.age, { days: status.profileAgeDays });
    const item = (entry: CouncilItem) => `#${entry.itemId} · ${entry.rank == null ? text.notListed : `#${entry.rank}`}`;
    const cell = (value: ReactNode, detail = age) => <td>{value}<br /><small>{text.reported} · {detail}</small></td>;
    const horizon = row.horizon === GearTargetHorizon.final ? text.final : row.horizon === GearTargetHorizon.untilNextTier ? text.next :
        row.horizon === GearTargetHorizon.stopgap ? text.stopgap : text.unknown;
    return <tr className={status.expired ? 'agenda-secondary' : undefined}>
        <th scope='row'>{status.label}<br /><small>{text.reported} · {age}{status.expired && ` · ${text.expired}`}</small></th>
        {cell(row.rank == null ? text.notListed : `#${row.rank}`)}
        {cell(horizon)}
        {cell(row.delta == null ? text.unknown : <>{format.number(row.delta)}<br />{row.deltaMethod}</>)}
        {cell(row.equipped ? item(row.equipped) : text.unknown, row.equipmentAgeDays == null ? age : format.fill(text.evidenceAge, { days: row.equipmentAgeDays }))}
        {cell(row.replacedSoonBy.length ? row.replacedSoonBy.map(item).join(', ') : text.none)}
        {cell(row.wins.length ? <ul>{row.wins.map(win => <li key={`${win.itemId}:${win.daysAgo}`}>
            {win.itemName ?? `#${win.itemId}`}{win.rank != null && ` · #${win.rank}`} · {format.fill(text.ago, { days: win.daysAgo })}
            {win.inDecisionLog && ` · ${text.written}`}</li>)}</ul> : text.none)}
        {cell(row.attendance?.length ? <ul>{row.attendance.map(week => <li key={week.startsOn}>{week.startsOn} – {week.endsOn}: {' '}
            {week.evidence === 'raidObserved' ? text.observed : week.evidence === 'captureOnly' ? text.capture : text.unknown}</li>)}</ul> : text.unknown)}
        <td>{children}</td>
    </tr>;
};

const ItemBoard = ({ board, workspaceId, refresh }: { board: CouncilBoard; workspaceId: Guid; refresh: () => Promise<void> }) => {
    const text = useTranslation(councilText);
    const [inputs, setInputs] = useState<CouncilInputs>({});
    const [excluded, setExcluded] = useState<Record<string, boolean>>({});
    const [record, setRecord] = useState(false);
    const groups = orderCouncil(board, inputs);
    const expired = board.candidates.filter(row => row.status.expired);
    // Keep the stored decision's candidate order independent of the session's rankings.
    const selected = board.candidates.filter(row => !row.status.expired && !excluded[row.status.memberId.toString()]).map(row => row.status.memberId);
    const headings: (keyof Text)[] = ['label', 'bis', 'longevity', 'upgrade', 'equipped', 'replaced', 'wins', 'attendance', 'input'];
    const order = sortLabel(board.rules, text);
    if (!selected.length && !expired.length && !groups.some(group => group.rows.length)) return <p role='status'>{text.empty}</p>;
    return <div className='agenda-stack'>
        <h2>#{board.itemId} · {text.templates[board.rules?.template ?? 0]}</h2>
        {order && <p>{text.sort} {order}</p>}
        <p className='agenda-secondary'>{text.replacementsHint}</p>
        <div style={{ overflowX: 'auto' }}><table>
            <thead><tr>{headings.map(heading => <th scope='col' key={heading}>{String(text[heading])}</th>)}</tr></thead>
            <tbody>{groups.flatMap(group => {
                const banner = group.rows.length > 1 ? [<tr key={`tie-${group.rows[0].status.memberId}`}><td colSpan={headings.length}>{group.missing ?
                    text.missing.replace('{criterion}', text[group.missing]) : text.tied}</td></tr>] : [];
                return [...banner, ...group.rows.map(row => {
                    const id = row.status.memberId.toString();
                    return <CandidateRow row={row} key={id}><CandidateInputs rules={board.rules} row={row} value={inputs[id] ?? {}}
                        change={value => setInputs({ ...inputs, [id]: value })} include={!excluded[id]} toggle={() => setExcluded({ ...excluded, [id]: !excluded[id] })} /></CandidateRow>;
                })];
            })}</tbody>
            <tbody>{expired.map(row => <CandidateRow row={row} key={row.status.memberId.toString()} />)}</tbody>
        </table></div>
        {selected.length > 40 && <p role='status'>{text.tooMany}</p>}
        {board.rules && <div><Button variant='solid' disabled={record || selected.length === 0 || selected.length > 40} onClick={() => setRecord(true)}>{text.record}</Button></div>}
        {record && <CouncilDecisionEditor workspaceId={workspaceId} itemId={board.itemId} memberIds={selected} raidId={board.raidId}
            close={() => { setRecord(false); void refresh(); }} />}
    </div>;
};

const CouncilWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(councilText);
    const [itemText, setItemText] = useState('');
    const [itemId, setItem] = useState(0);
    const [raid, setRaid] = useState(defaultRaid);
    const [member, setMember] = useState('');
    const [pending, setPending] = useState<Guid | 'all'>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const [invalidItem, setInvalidItem] = useState(false);
    const request = { workspaceId, itemId, raidId: raid };
    const [result, refetch] = ForItem.use(request);
    const [importProfile, setImport, clearImport] = ImportCouncilProfile.use();
    const [forget, setForget] = ForgetCouncilProfiles.use();
    const board = result.isReady && result.hasData ? result.data : undefined;
    const refresh = async () => { await refetch(request); };
    const upload = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const form = event.currentTarget;
        const file = new FormData(form).get('profile');
        if (!member || !(file instanceof File) || file.size < 1 || file.size > maxBytes) { setError(text.invalidFile); return; }
        setBusy(true);
        setError('');
        try {
            const contents = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            setImport({ workspaceId, memberId: Guid.parse(member), contents });
            const response = await importProfile.execute();
            if (!response.isSuccess) { setError(text.failed); return; }
            form.reset();
            setMember('');
            await refresh();
        } catch { setError(text.failed); }
        finally { clearImport(); setBusy(false); }
    };
    const remove = async () => {
        if (!pending) return false;
        setBusy(true);
        setError('');
        try {
            setForget({ workspaceId, all: pending === 'all', memberId: pending === 'all' ? undefined : pending });
            if (!(await forget.execute()).isSuccess) { setError(text.failed); return false; }
            await refresh();
            return true;
        } catch { setError(text.failed); return false; }
        finally { setBusy(false); }
    };
    return <QueryState {...result} hasData={result.hasData} isEmpty={!board} emptyMessage={text.workspace}>{board && <>
        {error && <p role='alert'>{error}</p>}
        <Surface className='agenda-stack'>
            <form onSubmit={event => void upload(event)}><fieldset disabled={busy} className='agenda-stack'>
                <label>{text.member} <select value={member} onChange={event => setMember(event.target.value)} required>
                    <option value=''>{text.choose}</option>{board.members.map(row => <option key={row.id.toString()} value={row.id.toString()}>{row.label}</option>)}
                </select></label>
                <label>{text.file} <input type='file' name='profile' accept='.json,application/json' required /></label>
                <div><Button type='submit' variant='solid'>{text.import}</Button></div>
            </fieldset></form>
            <h2>{text.profiles}</h2>
            <ul>{board.profiles.map(row => <li className={row.expired ? 'agenda-secondary' : undefined} key={row.memberId.toString()}>
                {row.label} · {text.until} {row.validUntil}{row.assumedValidity && ` (${text.assumed})`}{row.expired && ` · ${text.expired}`}{' '}
                <Button variant='ghost' disabled={busy} onClick={() => setPending(row.memberId)}>{text.forget}</Button>
            </li>)}</ul>
            {board.profiles.length > 0 && <div><Button variant='outline' disabled={busy} onClick={() => setPending('all')}>{text.forgetAll}</Button></div>}
        </Surface>
        <Dialog title={text.confirmForget} visible={pending !== undefined} buttons={DialogButtons.OkCancel} cancelLabel={text.cancel}
            initialFocus={DialogInitialFocus.Cancel} isBusy={busy} dismissable={!busy} onClose={() => { if (!busy) setPending(undefined); }}
            onCancel={() => { setPending(undefined); return !busy; }} onConfirm={async () => { const done = await remove(); if (done) setPending(undefined); return done; }} children={null} />
        <form onSubmit={event => {
            event.preventDefault();
            const value = readCouncilItem(itemText);
            setInvalidItem(value === undefined);
            if (value !== undefined) setItem(value);
        }}>
            <label>{text.pickItem} <input value={itemText} maxLength={2048} onChange={event => setItemText(event.target.value)} /></label>{' '}
            <Button type='submit' variant='outline'>{text.show}</Button>
        </form>
        {invalidItem && <p role='alert'>{text.invalidItem}</p>}
        {board.rules?.reset === LootReset.perRaid && board.raids.length > 0 && <label>{text.raid} <select value={raid.toString()} onChange={event => setRaid(Guid.parse(event.target.value))}>
            <option value={defaultRaid.toString()}>{text.latest}</option>{board.raids.map(row => <option value={row.id.toString()} key={row.id.toString()}>{new Date(row.lastAward).toLocaleString()}</option>)}
        </select></label>}
        {itemId !== 0 && board.itemId === itemId && <ItemBoard key={itemId} board={board} workspaceId={workspaceId} refresh={refresh} />}
    </>}</QueryState>;
};

export const CouncilBoardPanel = () => {
    const text = useTranslation(councilText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='agenda-stack agenda-stack--loose'>
        <h1 className='agenda-title'>{text.title}</h1>
        <p>{text.local}</p>
        {selected && !selected.isDemo ? <CouncilWorkspace key={selected.id.toString()} workspaceId={Guid.parse(selected.id.toString())} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};
