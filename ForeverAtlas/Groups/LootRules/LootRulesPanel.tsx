import { useId, useRef, useState, type ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextArea } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { refusalMessages, type CommandOutcome } from '../../Design/Commands/commandFeedback';
import { AtlasLink } from '../../Design/AtlasLink';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { TradeWindowHintLabel } from '../TradeWindows/TradeWindowHintLabel';
import { useTradeWindowHints } from '../TradeWindows/useTradeWindowHints';
import { AgreeLootRules } from './Agreeing/Agreeing';
import { ClassifyImportedAwards, type AwardSelection } from './Decisions/Classifying/ClassifyImportedAwards';
import { AwardHistoryImport } from './Decisions/Importing/AwardHistoryImport';
import { LootAwardSource } from './Decisions/Importing/LootAwardSource';
import { RecordLootDecision } from './Decisions/Recording/Recording';
import { ReviseLootDecision } from './Decisions/Revising/Revising';
import { VoidLootDecision } from './Decisions/Voiding/Voiding';
import { ForLootRules, type LootDecisionRow, type LootRulesPage } from './Listing/Listing';
import { LootClause } from './LootClause';
import { LootFairnessTable } from './LootFairnessTable';
import { LootReset } from './LootReset';
import { LootRole } from './LootRole';
import { LootTemplate } from './LootTemplate';
import type { LootRulesTerms } from './LootRulesTerms';
import { RetireLootRules } from './Retiring/Retiring';
import { UnreservedLoot } from './UnreservedLoot';
import { formatLootRules } from './lootRulesCard';
import { classifyAwardsText, lootRulesText } from './lootRulesText';
import '../../Agenda/agenda.css';
import '../groups.css';

type Text = ReturnType<typeof lootRulesText.forLocale>;
type Run = (run: () => Promise<CommandOutcome>) => Promise<boolean>;
type MemberOption = { id: Guid; label: string };
const currentRaid = Guid.parse('00000000-0000-0000-0000-000000000000');
const toggle = (values: Guid[], id: Guid) => values.some(value => value.toString() === id.toString())
    ? values.filter(value => value.toString() !== id.toString()) : [...values, id];
const defaults: LootRulesTerms = { template: LootTemplate.council, criteria: [LootClause.raidImpact], reset: LootReset.none,
    reserves: 0, tieRoll: false, unreserved: UnreservedLoot.none, priorities: [] };

const clauses = (text: Text) => [
    { value: LootClause.raidImpact, label: text.raidImpact }, { value: LootClause.bestInSlot, label: text.bis },
    { value: LootClause.upgradeSize, label: text.upgrade }, { value: LootClause.attendance, label: text.attendance },
    { value: LootClause.recentWins, label: text.recentWins }, { value: LootClause.mainSpec, label: text.ms },
    { value: LootClause.offSpec, label: text.os }, { value: LootClause.reserve, label: text.reserve },
    { value: LootClause.tieRoll, label: text.tieRoll }, { value: LootClause.openRoll, label: text.openRoll },
    { value: LootClause.priority, label: text.priority },
];

const MemberPick = ({ legend, members, selected, change }: { legend: string; members: MemberOption[]; selected: Guid[]; change: (id: Guid) => void }) =>
    <fieldset className='agenda-fieldset'><legend>{legend}</legend>{members.map(member => <label key={member.id.toString()}>
        <input type='checkbox' checked={selected.some(id => id.toString() === member.id.toString())} onChange={() => change(member.id)} /> {member.label}
    </label>)}</fieldset>;

const roleCodes = { tank: LootRole.tank, healer: LootRole.healer, damage: LootRole.damage } as const;
const parsePriorities = (draft: string) => draft.trim().split(/\r?\n/).map(row => {
    const [item, order = '', extra] = row.split(':');
    return { itemId: extra === undefined ? Number(item) : 0, order: order.split(',').map(choice => {
        const token = choice.trim().toLowerCase();
        const role = Object.prototype.hasOwnProperty.call(roleCodes, token) ? roleCodes[token as keyof typeof roleCodes] : undefined;
        return { role: role ?? LootRole.none, seat: role === undefined ? Number(token) : 0 };
    }) };
});

const RuleEditor = ({ workspaceId, page, run, close }: { workspaceId: Guid; page: LootRulesPage; run: Run; close: () => void }) => {
    const text = useTranslation(lootRulesText);
    const active = page.activeRules;
    const [draft, setDraft] = useState(active?.terms ?? defaults);
    const [agreedBy, setAgreed] = useState<Guid[]>([]);
    const [priorities, setPriorities] = useState(() => draft.priorities.map(row =>
        `${row.itemId}: ${row.order.map(choice => choice.seat || LootRole[choice.role].toLowerCase()).join(', ')}`).join('\n'));
    const [agree, setAgree] = AgreeLootRules.use();
    const changeTemplate = (template: LootTemplate) => setDraft({ ...defaults, template,
        criteria: template === LootTemplate.council ? defaults.criteria : [],
        reset: template === LootTemplate.mainSpecPlusOne ? LootReset.weekly : LootReset.none,
        reserves: template === LootTemplate.softReserve ? 1 : 0,
        tieRoll: template === LootTemplate.softReserve,
        unreserved: template === LootTemplate.softReserve ? UnreservedLoot.mainSpecThenOffSpec : UnreservedLoot.none });
    const save = async () => {
        const terms = { ...draft, priorities: draft.template === LootTemplate.priorityList ? parsePriorities(priorities) : [] };
        setAgree({ workspaceId, agreedBy, terms });
        if (await run(() => agree.execute())) close();
    };
    const criteria = clauses(text).slice(0, 5);
    return <Surface className='agenda-panel'>
        <LabeledDropdown label={text.template} value={draft.template} onChange={changeTemplate} options={[
            { value: LootTemplate.council, label: text.council }, { value: LootTemplate.mainSpecPlusOne, label: text.plusOne },
            { value: LootTemplate.softReserve, label: text.softReserve }, { value: LootTemplate.priorityList, label: text.priorityList },
        ]} />
        {draft.template === LootTemplate.council && <fieldset className='agenda-fieldset'><legend>{text.criteria}</legend><ol>
            {draft.criteria.map((clause, index) => <li key={clause}>{criteria.find(option => option.value === clause)?.label}
                <Button variant='ghost' disabled={index === 0} onClick={() => {
                    const order = [...draft.criteria];
                    [order[index - 1], order[index]] = [order[index], order[index - 1]];
                    setDraft({ ...draft, criteria: order });
                }}>{text.moveUp}</Button>
                <Button variant='ghost' onClick={() => setDraft({ ...draft, criteria: draft.criteria.filter(value => value !== clause) })}>{text.remove}</Button>
            </li>)}
        </ol><LabeledDropdown label={text.addCriterion} value={LootClause.unspecified} onChange={value => {
            if (value !== LootClause.unspecified) setDraft({ ...draft, criteria: [...draft.criteria, value] });
        }} options={[{ value: LootClause.unspecified, label: text.choose, disabled: true }, ...criteria.filter(option => !draft.criteria.includes(option.value))]} />
        </fieldset>}
        {draft.template === LootTemplate.mainSpecPlusOne && <LabeledDropdown label={text.reset} value={draft.reset}
            onChange={reset => setDraft({ ...draft, reset })} options={[{ value: LootReset.weekly, label: text.weekly }, { value: LootReset.perRaid, label: text.perRaid }]} />}
        {draft.template === LootTemplate.softReserve && <>
            <LabeledTextInput label={text.reserves} inputMode='numeric' value={String(draft.reserves)} onChange={value => setDraft({ ...draft, reserves: Number(value.replace(/\D/g, '')) })} />
            <p>{text.ties}</p><LabeledDropdown label={text.unreserved} value={draft.unreserved} onChange={unreserved => setDraft({ ...draft, unreserved })}
                options={[{ value: UnreservedLoot.mainSpecThenOffSpec, label: text.msBeforeOs }, { value: UnreservedLoot.openRoll, label: text.openRoll }]} />
        </>}
        {draft.template === LootTemplate.priorityList && <label>{text.priorities}<TextArea value={priorities} onChange={setPriorities} rows={4} />
            <small>{text.prioritiesHelp}</small></label>}
        {page.members.length > 0
            ? <MemberPick legend={text.agreement} members={page.members} selected={agreedBy} change={id => setAgreed(toggle(agreedBy, id))} />
            : <p>{text.noMembers} <AtlasLink to='/groups/members'>{text.addMembers}</AtlasLink></p>}
        <div className='agenda-inline'><Button variant='solid' disabled={agreedBy.length === 0} onClick={() => void save()}>{text.agree}</Button><Button variant='ghost' onClick={close}>{text.cancel}</Button></div>
    </Surface>;
};

const localDateTime = (date: Date) => new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 23);
const distinctRaids = (page: LootRulesPage) => [...new Map(page.awards.map(row => [row.decision.raidId.toString(), row])).values()];

interface CouncilPrefill { itemId: number; memberIds: Guid[]; raidId: Guid }

const AwardEditor = ({ workspaceId, page, previous, prefill, run, close }: {
    workspaceId: Guid; page: LootRulesPage; previous?: LootDecisionRow; prefill?: CouncilPrefill; run: Run; close: () => void;
}) => {
    const text = useTranslation(lootRulesText);
    const award = previous?.decision.award;
    const raids = distinctRaids(page);
    const [newRaid] = useState(() => Guid.create());
    const prefilledRaid = prefill ? raids.find(row => row.decision.raidId.toString() === prefill.raidId.toString()) : raids[0];
    const [raidId, setRaid] = useState(previous?.decision.raidId ?? prefilledRaid?.decision.raidId ?? newRaid);
    const [raidLabel, setRaidLabel] = useState(previous?.raidLabel ?? raids.find(row => row.decision.raidId.toString() === raidId.toString())?.raidLabel ?? '');
    const [itemId, setItem] = useState(award ? String(award.itemId) : prefill ? String(prefill.itemId) : '');
    const [date, setDate] = useState(() => localDateTime(award ? new Date(award.date) : new Date()));
    const [candidates, setCandidates] = useState(award?.candidates ?? prefill?.memberIds ?? []);
    const [winner, setWinner] = useState(award?.winner.toString() ?? '');
    const [clause, setClause] = useState(award?.clause ?? LootClause.unspecified);
    const [reason, setReason] = useState(previous?.reason ?? '');
    const [traded, setTraded] = useState(award?.traded ?? false);
    const tradeWindowHintId = useId();
    const matchItemId = Number(itemId);
    const tradeWindowHint = useTradeWindowHints(workspaceId, Number.isSafeInteger(matchItemId) && matchItemId > 0)(matchItemId);
    const [record, setRecord] = RecordLootDecision.use();
    const [revise, setRevise] = ReviseLootDecision.use();
    const members = [...page.members, ...(award?.candidates ?? []).filter(id => !page.members.some(member => member.id.toString() === id.toString()))
        .map(id => ({ id, label: text.forget }))];
    const save = async () => {
        if (!winner || !date) return;
        const change = { workspaceId, raidId, raidLabel, award: { itemId: Number(itemId), date: award && date === localDateTime(new Date(award.date)) ? award.date : new Date(date), candidates,
            winner: Guid.parse(winner), clause, traded }, reason };
        if (previous) setRevise({ ...change, decisionId: previous.decision.id });
        else setRecord(change);
        if (await run(() => previous ? revise.execute() : record.execute())) close();
    };
    return <Surface className='agenda-panel'>
        <LabeledTextInput label={text.itemId} value={itemId} inputMode='numeric' onChange={value => setItem(value.replace(/\D/g, ''))} />
        <LabeledDropdown label={text.raid} value={raidId.toString()} help={text.raidHelp} options={[
            { value: newRaid.toString(), label: text.newRaid }, ...raids.map(row => ({ value: row.decision.raidId.toString(), label: row.raidLabel ?? text.privateLabel })),
        ]} onChange={value => {
            setRaid(Guid.parse(value));
            setRaidLabel(raids.find(row => row.decision.raidId.toString() === value)?.raidLabel ?? '');
        }} />
        <LabeledTextInput label={text.raidLabel} value={raidLabel} onChange={setRaidLabel} maxLength={80} />
        <label>{text.date} <input type='datetime-local' value={date} step='0.001' onChange={event => setDate(event.target.value)} /></label>
        <MemberPick legend={text.candidates} members={members} selected={candidates} change={id => {
            setCandidates(toggle(candidates, id));
            if (winner === id.toString()) setWinner('');
        }} />
        <LabeledDropdown label={text.winner} value={winner} onChange={setWinner} options={[{ value: '', label: text.choose, disabled: true },
            ...members.filter(member => candidates.some(id => id.toString() === member.id.toString())).map(member => ({ value: member.id.toString(), label: member.label }))]} />
        <LabeledDropdown label={text.clause} value={clause} onChange={setClause}
            options={[{ value: LootClause.unspecified, label: text.choose, disabled: true }, ...clauses(text)]} />
        <LabeledTextInput label={text.reason} help={text.reasonHelp} maxLength={200} value={reason} onChange={setReason} />
        <div>
            <label><input type='checkbox' checked={traded} aria-describedby={tradeWindowHint ? tradeWindowHintId : undefined}
                onChange={event => setTraded(event.target.checked)} /> {text.traded}</label>
            <TradeWindowHintLabel hint={tradeWindowHint} id={tradeWindowHintId} />
        </div>
        <div className='agenda-inline'><Button variant='solid' disabled={!winner || !date} onClick={() => void save()}>{previous ? text.revise : text.newAward}</Button>
            <Button variant='ghost' onClick={close}>{text.cancel}</Button></div>
    </Surface>;
};

const awardTitle = ({ raidLabel, decision: { award, source } }: LootDecisionRow, text: Text, format: ReturnType<typeof useMessageFormat>, civilDate: Intl.DateTimeFormat) =>
    `#${award.itemId} · ${raidLabel ?? (source != null ? text.unknownInstance : text.privateLabel)} · ${source != null ? civilDate.format(new Date(award.date)) : format.instant(award.date)}`;

type DecisionCardProps = {
    row: LootDecisionRow;
    versions: LootRulesPage['versions'];
    text: Text;
    format: ReturnType<typeof useMessageFormat>;
    civilDate: Intl.DateTimeFormat;
    member: (id: Guid) => string;
    disabled: boolean;
    selection?: AwardSelection;
    revise: () => void;
    voidAward: () => void;
    changeRule?: ReactNode;
};

const DecisionCard = ({ row, versions, text, format, civilDate, member, disabled, selection, revise, voidAward, changeRule }: DecisionCardProps) => {
    const { decision } = row;
    const { award } = decision;
    const rules = versions.find(version => version.id.toString() === decision.versionId?.toString());
    const imported = decision.source != null;
    const importedFrom = imported && format.fill(text.importedFrom, {
        addon: decision.source === LootAwardSource.gargul ? 'Gargul' : 'RCLootCouncil Classic',
    });
    const clause = [clauses(text).find(option => option.value === award.clause)?.label, importedFrom].filter(Boolean).join(' · ');
    const name = awardTitle(row, text, format, civilDate);
    const title = <strong>{name}</strong>;
    return <Surface className='agenda-panel'>
        {selection ? <label><input type='checkbox' aria-label={`${name} · ${member(award.winner)}`} checked={selection.checked} onChange={selection.toggle} /> {title}</label> : title}
        <div>{text.winner}: {member(award.winner)} · {text.clause}: {clause}</div>
        {!imported && <div>{text.candidates}: {award.candidates.map(member).join(', ')}</div>}
        {rules ? <div>{text.rulesVersion} {format.instant(rules.agreedAt)}</div> : imported && <div>{text.noAgreedRules}</div>}
        {row.reason && <div>{row.reason}</div>}
        {award.traded && <div>{text.traded}</div>}
        <div className='agenda-inline'>{!imported && <Button variant='outline' disabled={disabled} onClick={revise}>{text.revise}</Button>}
            {changeRule}
            <Button variant='ghost' disabled={disabled} onClick={voidAward}>{text.void}</Button></div>
    </Surface>;
};

const RulesCard = ({ terms, status, copy, languageChanged, editDisabled, edit }: {
    terms?: LootRulesTerms; status: string | undefined; copy: (value: string) => unknown; languageChanged: () => void; editDisabled: boolean; edit: () => void;
}) => {
    const text = useTranslation(lootRulesText);
    const appLanguage = useLocale()?.formatLocale?.startsWith('nb') ? 'nb' : 'en';
    const [chosenLanguage, setChosenLanguage] = useState<'en' | 'nb'>();
    const language = chosenLanguage ?? appLanguage;
    const rulesText = terms && formatLootRules(terms, language);
    return <Surface className='agenda-panel'><h2 className='agenda-heading'>{text.card}</h2>
        {rulesText && <LabeledDropdown label={text.cardLanguage} value={language} onChange={value => { setChosenLanguage(value); languageChanged(); }}
            options={[{ value: 'en', label: 'English' }, { value: 'nb', label: 'Norsk bokmål' }]} />}
        {rulesText ? <ShareableTextPreview value={rulesText} /> : <p>{text.inactive}</p>}
        <div className='agenda-inline'>
            {rulesText && <Button variant='outline' onClick={() => { void copy(rulesText); }}>{text.copy}</Button>}
            <Button variant='outline' disabled={editDisabled} onClick={edit}>{text.edit}</Button>
        </div>
        {rulesText && status && <p role='status'>{status}</p>}
    </Surface>;
};

const isWithoutRule = ({ decision }: LootDecisionRow) => decision.source != null && decision.award.clause === LootClause.unspecified;
const hasImportedRule = ({ decision }: LootDecisionRow) => decision.source != null && decision.award.clause !== LootClause.unspecified;

type DecisionLogProps = {
    workspaceId: Guid;
    page: LootRulesPage;
    member: (id: Guid) => string;
    disabled: boolean;
    item: string;
    filterItem: (item: string) => void;
    revise: (row: LootDecisionRow) => void;
    voidAward: (row: LootDecisionRow) => void;
    onClassified: () => void;
};

const DecisionLog = ({ workspaceId, page, member, disabled, item, filterItem, revise, voidAward, onClassified }: DecisionLogProps) => {
    const text = useTranslation(lootRulesText);
    const classifyText = useTranslation(classifyAwardsText);
    const format = useMessageFormat();
    const [withoutRule, setWithoutRule] = useState(false);
    const [changing, setChanging] = useState<string>();
    const [status, setStatus] = useState('');
    const focusOn = useRef<string>(undefined);
    const civilDate = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const awards = page.awards.filter(row => (!item || row.decision.award.itemId === Number(item)) && (!withoutRule || isWithoutRule(row)));
    const countWithoutRule = page.awards.filter(isWithoutRule).length;
    const describe = (row: LootDecisionRow) => `${awardTitle(row, text, format, civilDate)} · ${member(row.decision.award.winner)}`;
    const closeChange = () => {
        focusOn.current = changing;
        setChanging(undefined);
    };
    const changeButton = (row: LootDecisionRow) => {
        const id = row.decision.id.toString();
        // The button is replaced by the form while the rule is changed, so it takes focus once when it comes back.
        const takeFocus = (button: HTMLButtonElement | null) => {
            if (!button || focusOn.current !== id) return;
            focusOn.current = undefined;
            button.focus();
        };
        return hasImportedRule(row) && <Button ref={takeFocus} variant='outline' disabled={disabled} aria-label={format.fill(classifyText.changeFor, { award: describe(row) })}
            onClick={() => { setStatus(''); setChanging(id); }}>{classifyText.change}</Button>;
    };
    const card = (row: LootDecisionRow, selection?: AwardSelection, changeRule?: ReactNode) => <DecisionCard key={row.decision.id.toString()} row={row} versions={page.versions} text={text}
        format={format} civilDate={civilDate} member={member} disabled={disabled} selection={selection} revise={() => revise(row)} voidAward={() => voidAward(row)} changeRule={changeRule} />;
    const logRow = (row: LootDecisionRow) => row.decision.id.toString() === changing
        ? <ClassifyImportedAwards key={changing} workspaceId={workspaceId} rows={[row]} clauseOptions={clauses(text)} card={card} describe={describe}
            correction={{ from: row.decision.award.clause, cancel: closeChange }}
            onClassified={() => { setStatus(classifyText.changed); closeChange(); onClassified(); }} />
        : card(row, undefined, changeButton(row));
    return <>
        <LabeledTextInput label={text.itemFilter} inputMode='numeric' value={item} onChange={value => filterItem(value.replace(/\D/g, ''))} />
        {(countWithoutRule > 0 || withoutRule) && <label><input type='checkbox' checked={withoutRule}
            onChange={event => { setWithoutRule(event.target.checked); setChanging(undefined); setStatus(''); }} /> {format.fill(classifyText.filter, { count: countWithoutRule })}</label>}
        <div role='status'>{status}</div>
        {withoutRule ? <ClassifyImportedAwards workspaceId={workspaceId} rows={awards} clauseOptions={clauses(text)} card={card} onClassified={onClassified}
            describe={describe} /> : awards.map(logRow)}
        {awards.length === 0 && <p>{text.empty}</p>}
    </>;
};

const LootRulesWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(lootRulesText);
    const format = useMessageFormat();
    const [raid, setRaid] = useState(currentRaid.toString());
    const [item, setItem] = useState('');
    const [editing, setEditing] = useState<'rules' | 'award' | LootDecisionRow>();
    const [message, setMessage] = useState('');
    const [status, setStatus] = useState('');
    const [busy, setBusy] = useState(false);
    const request = { workspaceId, raidId: Guid.parse(raid) };
    const [current, refresh] = ForLootRules.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), raid);
    useRefreshOn(usePrivatePagesChangeToken(workspaceId), () => { void refresh(request); }, true);
    const [retire, setRetire] = RetireLootRules.use();
    const [voidAward, setVoid] = VoidLootDecision.use();
    const page = result.isReady && result.hasData ? result.data : undefined;
    const member = (id: Guid) => page?.members.find(row => row.id.toString() === id.toString())?.label ?? text.forget;
    const time = (date: Date) => format.instant(new Date(date));
    const run: Run = async action => {
        setBusy(true);
        setMessage('');
        try {
            const outcome = await action();
            if (outcome.isSuccess) { await refresh(request); return true; }
            setMessage(refusalMessages(outcome, text.failed).join(' '));
        } catch { setMessage(text.failed); }
        finally { setBusy(false); }
        return false;
    };
    const copy = async (rules: string) => {
        try { await navigator.clipboard.writeText(rules); setStatus(text.copied); }
        catch { setStatus(text.copyFailed); }
    };
    return <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={() => refresh(request)} hasData={result.hasData} isEmpty={!page} emptyMessage={text.workspace}>{page && <>
        {message && <p role='alert'>{message}</p>}
        <RulesCard terms={page.activeRules?.terms} status={status} copy={copy} languageChanged={() => setStatus('')} editDisabled={busy || !!editing} edit={() => setEditing('rules')} />
        <fieldset disabled={busy} className='agenda-stack groups-fieldset'>
            {editing === 'rules' && <RuleEditor workspaceId={workspaceId} page={page} run={run} close={() => setEditing(undefined)} />}
            <h2 className='agenda-heading'>{text.versions}</h2>
            <ul>{[...page.versions].reverse().map(version => <li key={version.id.toString()}>
                {text.agreed} {time(version.agreedAt)} {text.by} {version.agreedBy.map(member).join(', ')}{' '}
                {version.retiredAt ? `${text.retired}: ${time(version.retiredAt)}` :
                    <Button variant='ghost' onClick={() => { setRetire({ workspaceId, versionId: version.id }); void run(() => retire.execute()); }}>{text.retire}</Button>}
            </li>)}</ul>
            <LootFairnessTable fairness={page.fairness} showCounter={page.activeRules?.terms.template === LootTemplate.mainSpecPlusOne}
                clauseLabel={clause => clauses(text).find(option => option.value === clause)?.label ?? text.noClause}>
                {page.activeRules?.terms.reset === LootReset.perRaid && <LabeledDropdown label={text.raid} value={raid} onChange={setRaid} options={[
                    { value: currentRaid.toString(), label: text.choose }, ...distinctRaids(page).map(row => ({ value: row.decision.raidId.toString(), label: row.raidLabel ?? text.privateLabel })),
                ]} />}
            </LootFairnessTable>
            <h2 className='agenda-heading'>{text.decisions}</h2>
            <AwardHistoryImport workspaceId={workspaceId} onImported={() => { void refresh(request); }} />
            <div><Button variant='solid' disabled={!!editing || page.versions.length === 0} onClick={() => setEditing('award')}>{text.newAward}</Button></div>
            {(editing === 'award' || typeof editing === 'object') && <AwardEditor workspaceId={workspaceId} page={page}
                previous={typeof editing === 'object' ? editing : undefined} run={run} close={() => setEditing(undefined)} />}
            <DecisionLog workspaceId={workspaceId} page={page} member={member} disabled={!!editing} item={item} filterItem={setItem} revise={setEditing}
                voidAward={row => { setVoid({ workspaceId, decisionId: row.decision.id }); void run(() => voidAward.execute()); }}
                onClassified={() => { void refresh(request); }} />
        </fieldset>
    </>}</PrivatePageQueryState>;
};

export const LootRulesPanel = () => {
    const text = useTranslation(lootRulesText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='agenda-stack agenda-stack--loose'><h1 className='agenda-title'>{text.title}</h1>
        {selected && !selected.isDemo ? <LootRulesWorkspace key={selected.id.toString()} workspaceId={Guid.parse(selected.id.toString())} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};

export const CouncilDecisionEditor = ({ workspaceId, itemId, memberIds, raidId, recorded, close, changeToken }: CouncilPrefill & {
    workspaceId: Guid; recorded: () => void; close: () => void; changeToken?: string;
}) => {
    const text = useTranslation(lootRulesText);
    const request = { workspaceId, raidId };
    const [current, refresh] = ForLootRules.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), String(raidId), itemId);
    useRefreshOn(changeToken, () => { void refresh(request); }, true);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const page = result.hasData ? result.data : undefined;
    const run: Run = async action => {
        setBusy(true);
        setError('');
        try {
            const outcome = await action();
            if (outcome.isSuccess) return true;
            setError(refusalMessages(outcome, text.failed).join(' '));
        } catch { setError(text.failed); }
        finally { setBusy(false); }
        return false;
    };
    // Closing also follows a cancel, so only a successful command reports the decision as recorded.
    const recordDecision: Run = async action => {
        const succeeded = await run(action);
        if (succeeded) recorded();
        return succeeded;
    };
    return <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={() => refresh(request)} hasData={result.hasData} isEmpty={!page?.activeRules} emptyMessage={text.inactive}>
        {page?.activeRules && <fieldset disabled={busy} className='agenda-stack groups-fieldset'>
            {error && <p role='alert'>{error}</p>}
            <AwardEditor workspaceId={workspaceId} page={page} prefill={{ itemId, memberIds, raidId }} run={recordDecision} close={close} />
        </fieldset>}
    </PrivatePageQueryState>;
};
