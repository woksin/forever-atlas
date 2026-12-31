import { useId, useState, type FormEvent, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button, Checkbox, NumberInput, Surface } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Guid } from '@cratis/fundamentals';
import { followAnchor } from '../../Design/followAnchor';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GearTargetHorizon } from '../../Progression/Gear/Targets/GearTargetHorizon';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CouncilDecisionEditor } from '../LootRules/LootRulesPanel';
import { LootClause } from '../LootRules/LootClause';
import { LootReset } from '../LootRules/LootReset';
import { LootRole } from '../LootRules/LootRole';
import { LootTemplate } from '../LootRules/LootTemplate';
import { UnreservedLoot } from '../LootRules/UnreservedLoot';
import { ForItem, type CouncilBoard, type CouncilCandidate, type CouncilItem } from './Board/CouncilBoard';
import { chooseCouncilItem, decideCouncilDrop, noCouncilDrops } from './Board/councilDrops';
import { councilPerspectives, orderCouncil, type CouncilInput, type CouncilInputs } from './Board/councilOrder';
import { ImportCouncilProfile } from './Importing/Importing';
import { ForgetCouncilProfiles } from './Forgetting/Forgetting';
import { CouncilDropsPanel } from './CouncilDropsPanel';
import { CouncilReadinessPanel } from './CouncilReadinessPanel';
import { CouncilWantedPanel } from './CouncilWantedPanel';
import { councilText } from './councilText';
import '../../Agenda/agenda.css';
import '../groups.css';

const defaultRaid = Guid.parse('00000000-0000-0000-0000-000000000000');
const maxBytes = 256 * 1024;
type Text = ReturnType<typeof councilText.forLocale>;

/** A labeled number field; an emptied field reports no value. */
const NumberField = ({ label, value, onChange }: { label: string; value?: number; onChange: (value: number | undefined) => void }) => {
    const id = useId();
    return <div className='labeled-field'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} value={value ?? null} useGrouping={false} maximumFractionDigits={20} showSteppers={false}
            onChange={next => onChange(next ?? undefined)} />
    </div>;
};

const CandidateInputs = ({ rules, row, value, change, include, toggle }: {
    rules: CouncilBoard['rules']; row: CouncilCandidate; value: CouncilInput; change: (input: CouncilInput) => void; include: boolean; toggle: () => void;
}) => {
    const text = useTranslation(councilText);
    const readBoolean = (input: string) => input === '' ? undefined : input === 'yes';
    const boolValue = (input: boolean | undefined) => input === undefined ? '' : input ? 'yes' : 'no';
    const mainSpec = rules?.template === LootTemplate.mainSpecPlusOne ||
        (rules?.template === LootTemplate.softReserve && rules.unreserved === UnreservedLoot.mainSpecThenOffSpec);
    return <div className='agenda-stack'>
        {mainSpec && <LabeledDropdown label={text.mainSpec} value={boolValue(value.mainSpec)} onChange={next => change({ ...value, mainSpec: readBoolean(next) })}
            options={[{ value: '', label: text.choose }, { value: 'yes', label: text.ms }, { value: 'no', label: text.os }]} />}
        {rules?.template === LootTemplate.mainSpecPlusOne && <span>{text.plusOne}: {row.plusOne} · {text.written}</span>}
        {rules?.template === LootTemplate.softReserve && <LabeledDropdown label={text.reserved} value={boolValue(value.reserved)}
            onChange={next => change({ ...value, reserved: readBoolean(next) })}
            options={[{ value: '', label: text.choose }, { value: 'yes', label: text.yes }, { value: 'no', label: text.no }]} />}
        {rules?.template === LootTemplate.priorityList && <>
            <NumberField label={text.seat} value={value.seat}
                onChange={seat => change({ ...value, seat: seat !== undefined && Number.isInteger(seat) && seat >= 0 && seat <= 40 ? seat : undefined })} />
            <LabeledDropdown<LootRole | ''> label={text.role} value={value.role ?? ''} onChange={role => change({ ...value, role: role === '' ? undefined : role })}
                options={[{ value: '', label: text.choose }, { value: LootRole.none, label: text.noRole }, { value: LootRole.tank, label: text.tank },
                    { value: LootRole.healer, label: text.healer }, { value: LootRole.damage, label: text.damage }]} />
        </>}
        {rules?.criteria.includes(LootClause.raidImpact) && <NumberField label={text.impact} value={value.impact} onChange={impact => change({ ...value, impact })} />}
        <Checkbox checked={include} onChange={toggle} label={text.include} />
    </div>;
};

const clauseLabels = (text: Text): Partial<Record<LootClause, string>> => ({
    [LootClause.raidImpact]: text.impact, [LootClause.bestInSlot]: `${text.bis} / ${text.longevity}`, [LootClause.upgradeSize]: text.upgrade,
    [LootClause.attendance]: text.attendance, [LootClause.recentWins]: text.wins,
});

const sortLabel = (rules: CouncilBoard['rules'], text: Text): string | undefined => {
    switch (rules?.template) {
        case LootTemplate.council: {
            const criteria = clauseLabels(text);
            return rules.criteria.map(clause => criteria[clause]).filter(Boolean).join(' → ');
        }
        case LootTemplate.mainSpecPlusOne: return `${text.mainSpec} → ${text.plusOne}`;
        case LootTemplate.softReserve: return rules.unreserved === UnreservedLoot.mainSpecThenOffSpec ? `${text.reserved} → ${text.mainSpec}` : text.reserved;
        case LootTemplate.priorityList: return text.priority;
    }
};

/** A compact count of observed weeks; a week without an observation is never reported as absence. */
const AttendanceCell = ({ weeks }: { weeks: CouncilCandidate['attendance'] }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    if (!weeks?.length) return <>{text.unknown}</>;
    const observed = weeks.filter(week => week.evidence === 'raidObserved').length;
    return <details className='agenda-details'>
        <summary>{format.fill(text.attendanceSummary, { observed, total: weeks.length })}</summary>
        <ul>{weeks.map(week => <li key={week.startsOn}>{week.startsOn} – {week.endsOn}: {' '}
            {week.evidence === 'raidObserved' ? text.observed : week.evidence === 'captureOnly' ? text.capture : text.unknown}</li>)}</ul>
    </details>;
};

const CandidateRow = ({ row, children }: { row: CouncilCandidate; children?: ReactNode }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const { status } = row;
    const age = format.fill(text.age, { days: status.profileAgeDays });
    const rank = (entry: Pick<CouncilItem, 'rank' | 'notListed'>) =>
        entry.notListed ? text.notListed : entry.rank == null ? text.wanted.rankUnknown : `#${entry.rank}`;
    const item = (entry: CouncilItem) => `#${entry.itemId} · ${rank(entry)}`;
    // The candidate cell states the import age once; a cell repeats an age only when its evidence has a different one.
    const equippedAge = row.equipmentAgeDays == null || row.equipmentAgeDays === status.profileAgeDays ? undefined :
        format.fill(text.evidenceAge, { days: row.equipmentAgeDays });
    const horizon = row.horizon === GearTargetHorizon.final ? text.final : row.horizon === GearTargetHorizon.untilNextTier ? text.next :
        row.horizon === GearTargetHorizon.stopgap ? text.stopgap : text.unknown;
    return <tr className={status.expired ? 'agenda-secondary' : undefined}>
        <th scope='row'>{status.label}<br /><small>{text.reported} · {age}{status.expired && ` · ${text.expired}`}</small></th>
        <td>{rank(row)}</td>
        <td>{horizon}</td>
        <td>{row.delta == null ? text.unknown : <>{format.number(row.delta)}<br />{row.deltaMethod}</>}</td>
        <td>{row.equipped ? item(row.equipped) : text.unknown}{equippedAge && <><br /><small>{equippedAge}</small></>}</td>
        <td>{row.replacedSoonBy.length ? row.replacedSoonBy.map(item).join(', ') : text.none}</td>
        <td>{row.wins.length ? <ul>{row.wins.map(win => <li key={`${win.itemId}:${win.daysAgo}`}>
            {win.itemName ?? `#${win.itemId}`}{win.rank != null && ` · #${win.rank}`} · {format.fill(text.ago, { days: win.daysAgo })}
            {win.inDecisionLog && ` · ${text.written}`}</li>)}</ul> : text.none}
            {row.steppedAside.length > 0 && <div><small>{text.steppedAside} {row.steppedAside.map(entry =>
                `#${entry.itemId} · ${format.fill(text.ago, { days: entry.daysAgo })}`).join(', ')}</small></div>}</td>
        <td><AttendanceCell weeks={row.attendance} /></td>
        <td className='groups-table__input'>{children}</td>
    </tr>;
};

/** Each agreed criterion on its own, so a disagreement between criteria is visible before the council decides. */
const Perspectives = ({ board, inputs }: { board: CouncilBoard; inputs: CouncilInputs }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const perspectives = councilPerspectives(board, inputs);
    if (perspectives.length < 2) return null;
    const labels = clauseLabels(text);
    const names = (rows: CouncilCandidate[]) => rows.map(row => row.status.label).join(', ');
    const leading = ({ leaders }: (typeof perspectives)[number]) => {
        if (!leaders.length) return text.leadsUnknown;
        if (leaders.length === 1) return names(leaders);
        return leaders.length === board.candidates.filter(row => !row.status.expired).length
            ? text.leadsEqual : format.fill(text.leadsTied, { names: names(leaders) });
    };
    return <section className='agenda-stack'>
        <h3 className='agenda-heading'>{text.perspectives}</h3>
        <p className='agenda-secondary'>{text.perspectivesHint}</p>
        <ul className='groups-list'>{perspectives.map(row => <li key={row.clause}>
            {labels[row.clause]}: <strong>{leading(row)}</strong>
            {row.leaders.length > 0 && row.unknown.length > 0 && ` · ${format.fill(text.unknownFor, { names: names(row.unknown) })}`}
        </li>)}</ul>
    </section>;
};

const ItemBoard = ({ board, workspaceId, recorded, refresh, changeToken }: {
    board: CouncilBoard; workspaceId: Guid; recorded: () => void; refresh: () => Promise<void>; changeToken?: string;
}) => {
    const text = useTranslation(councilText);
    const [inputs, setInputs] = useState<CouncilInputs>({});
    const [excluded, setExcluded] = useState<Record<string, boolean>>({});
    const [record, setRecord] = useState(false);
    const headingId = useId();
    const groups = orderCouncil(board, inputs);
    const expired = board.candidates.filter(row => row.status.expired);
    // Keep the stored decision's candidate order independent of the session's rankings.
    const selected = board.candidates.filter(row => !row.status.expired && !excluded[row.status.memberId.toString()]).map(row => row.status.memberId);
    const headings: (keyof Text)[] = ['label', 'bis', 'longevity', 'upgrade', 'equipped', 'replaced', 'wins', 'attendance', 'input'];
    const order = sortLabel(board.rules, text);
    if (!selected.length && !expired.length && !groups.some(group => group.rows.length)) return <p role='status'>{text.empty}</p>;
    return <div className='agenda-stack'>
        <h2 id={headingId} className='agenda-heading'>#{board.itemId} · {text.templates[board.rules?.template ?? 0]}</h2>
        {order && <p>{text.sort} {order}</p>}
        <p className='agenda-secondary'>{text.replacementsHint}</p>
        <div className='groups-scroll' role='region' aria-labelledby={headingId} tabIndex={0}><table className='groups-table'>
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
        <Perspectives inputs={inputs} board={{ ...board, candidates: board.candidates.filter(row => !excluded[row.status.memberId.toString()]) }} />
        {selected.length > 40 && <p role='status'>{text.tooMany}</p>}
        {board.rules && <div><Button variant='solid' disabled={record || selected.length === 0 || selected.length > 40} onClick={() => setRecord(true)}>{text.record}</Button></div>}
        {record && <CouncilDecisionEditor workspaceId={workspaceId} itemId={board.itemId} memberIds={selected} raidId={board.raidId}
            changeToken={changeToken} recorded={recorded} close={() => { setRecord(false); void refresh(); }} />}
    </div>;
};

const boardArea = 'council-board';

const CouncilWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const [queue, setQueue] = useState(noCouncilDrops);
    const drop = queue.drops.find(row => row.key === queue.currentKey);
    const itemId = drop?.itemId ?? 0;
    const [raid, setRaid] = useState(defaultRaid);
    const [member, setMember] = useState('');
    const [pending, setPending] = useState<Guid | 'all'>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const request = { workspaceId, itemId, raidId: raid };
    const [current, refetch] = ForItem.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), itemId, String(raid));
    const [importProfile, setImport, clearImport] = ImportCouncilProfile.use();
    const [forget, setForget] = ForgetCouncilProfiles.use();
    const board = result.isReady && result.hasData ? result.data : undefined;
    // The drops stay outside the query state, which removes its content while another item loads.
    const shown = result.isAuthorized && (result.isSuccess || result.isPerforming) ? board : undefined;
    const refresh = async () => { await refetch(request); };
    const changeToken = usePrivatePagesChangeToken(workspaceId);
    useRefreshOn(changeToken, () => { void refresh(); }, true);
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
    const dropsVisible = !!shown || queue.nextKey > 1;
    const choose = (chosenItem: number) => {
        const chosen = chooseCouncilItem(queue, chosenItem);
        if (chosen.full) return false;
        setQueue(chosen.queue);
        // The board is below the list, and the profiles above it reload for the new item.
        followAnchor(boardArea);
        return true;
    };
    return <>
    <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={refresh} hasData={result.hasData} isEmpty={!board} emptyMessage={text.workspace}>{board && <>
        {error && <p role='alert'>{error}</p>}
        <CouncilReadinessPanel board={board} workspaceId={workspaceId} />
        <Surface className='agenda-panel agenda-panel--loose'>
            <form onSubmit={event => void upload(event)}><fieldset disabled={busy} className='agenda-stack groups-fieldset'>
                <LabeledDropdown label={text.member} value={member} onChange={setMember} required disabled={busy} className='agenda-start' width='240px'
                    options={[{ value: '', label: text.choose }, ...board.members.map(row => ({ value: row.id.toString(), label: row.label }))]} />
                <label className='groups-file'>{text.file} <input type='file' name='profile' accept='.json,application/json' required /></label>
                <div><Button type='submit' variant='solid' disabled={!member}>{text.import}</Button></div>
            </fieldset></form>
            <h2 className='agenda-heading'>{text.profiles}</h2>
            <ul className='groups-list'>{board.profiles.map(row => <li className={row.expired ? 'agenda-inline agenda-secondary' : 'agenda-inline'} key={row.memberId.toString()}>
                {row.label} · {text.until} {row.validUntil}{row.assumedValidity && ` (${text.assumed})`}{row.expired && ` · ${text.expired}`}{' '}
                <Button variant='ghost' disabled={busy} onClick={() => setPending(row.memberId)}>{text.forget}</Button>
            </li>)}</ul>
            {board.profiles.length > 0 && <div><Button variant='outline' disabled={busy} onClick={() => setPending('all')}>{text.forgetAll}</Button></div>}
        </Surface>
        <Dialog title={text.confirmForget} visible={pending !== undefined} buttons={DialogButtons.OkCancel} okLabel={text.forgetConfirm} cancelLabel={text.cancel}
            initialFocus={DialogInitialFocus.Cancel} isBusy={busy} dismissable={!busy} onClose={() => { if (!busy) setPending(undefined); }}
            onCancel={() => { setPending(undefined); return !busy; }} onConfirm={async () => { const done = await remove(); if (done) setPending(undefined); return done; }} children={null} />
    </>}</PrivatePageQueryState>
    {dropsVisible && <CouncilWantedPanel workspaceId={workspaceId} changeToken={changeToken} queue={queue} choose={choose} />}
    {/* Always mounted, so the item box keeps its text while the query state changes. */}
    <div id={boardArea} {...(dropsVisible && { role: 'group', tabIndex: -1, 'aria-label': text.wanted.area, className: 'agenda-stack agenda-stack--loose' })}>
        <CouncilDropsPanel ready={!!shown} queue={queue} change={setQueue} />
        {shown && <>
            {shown.rules?.reset === LootReset.perRaid && shown.raids.length > 0 && <LabeledDropdown label={text.raid} value={raid.toString()} className='agenda-start' width='240px'
                onChange={value => setRaid(Guid.parse(value))} options={[{ value: defaultRaid.toString(), label: text.latest },
                    ...shown.raids.map(row => ({ value: row.id.toString(), label: format.dateTime(row.lastAward) }))]} />}
            {drop && shown.itemId === itemId && <ItemBoard key={drop.key} board={shown} workspaceId={workspaceId}
                recorded={() => setQueue(latest => decideCouncilDrop(latest, drop.key))} refresh={refresh} changeToken={changeToken} />}
        </>}
    </div>
    </>;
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
