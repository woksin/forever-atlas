// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ShareableTextPreview } from '../../../Exporting/ExportNotice';
import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { ObservedLockoutsInWorkspace } from '../../../Agenda/Lockouts/Observing/Observing';
import { SoftReservesPanel } from '../../../Agenda/SoftReserves/SoftReservesPanel';
import { TimersInWorkspace } from '../../../Agenda/Timers/Listing/Listing';
import { EquipmentInWorkspace } from '../../../Characters/Roster/Detail/Detail';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { useSpecSnapshot } from '../../../Characters/Talents/SpecSnapshot/useSpecSnapshot';
import { formatCopper, formatRelative } from '../../../Design/format';
import { repairQuoteLabel } from '../../../Characters/Equipment/Audit/repairQuote';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { RestockInWorkspace } from '../../../Inventory/Restock/Shortfall/Shortfall';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { useEquipmentWarnings } from '../../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { PreferencesForWorkspace } from '../../../Today/Preferences/Setting/Setting';
import { EncounterNotesForRun } from '../../EncounterPrep/EncounterNotesForRun';
import type { EncounterPrepNoteRow } from '../../EncounterPrep/Listing/Listing';
import type { RaidPlan } from '../../Raids/Plans/Plans';
import type { RaidPrepOverview } from '../Readiness/Readiness';
import { checklistLines, cooldownLines, evidenceLines, gearLines, instanceKey, instanceOptions, manualLockoutLines, observedLockoutLines, readIssue, restockLines, shareableChecklistLines, snapshotAge } from './groupRunEvidence';
import type { PrepRead, Presentation } from './groupRunEvidence';
import { groupRunPrepText } from './groupRunPrepText';
import '../RaidPrep.css';

interface WorkspaceEvidence {
    workspaceId: Guid;
    names: ItemNames;
    now: Date;
    isDemo: boolean;
    prep: PrepRead<RaidPrepOverview>;
    raids: PrepRead<RaidPlan>;
    encounterNotes?: readonly EncounterPrepNoteRow[];
}

interface EvidenceSection {
    title: string;
    lines: string[];
    shareLines?: string[];
    note?: string;
}

const Section = ({ title, lines, note }: EvidenceSection) => (
    <div>
        <h3 className='raid-prep-subheading'>{title}</h3>
        {note && <span className='raid-prep-caption raid-prep-muted'>{note}</span>}
        <ul className='raid-prep-list raid-prep-wrap'>
            {lines.map((line, index) => <li className='raid-prep-body' key={`${index}:${line}`}>{line}</li>)}
        </ul>
    </div>
);

const CopySummary = ({ heading, sections }: { heading: string; sections: EvidenceSection[] }) => {
    const text = useTranslation(groupRunPrepText);
    const [status, setStatus] = useState<'copied' | 'copyFailed'>();
    const summary = [heading, ...sections.flatMap(({ title, shareLines }) => shareLines?.length ? [`${title}: ${shareLines.join('; ')}`] : [])]
        .map(line => line.replace(/\s+/g, ' ').trim()).join('\n');
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(summary);
            setStatus('copied');
        } catch {
            setStatus('copyFailed');
        }
    };
    return (
        <div className='raid-prep-stack raid-prep-stack--small'>
            <ShareableTextPreview value={summary} />
            <Button variant='outline' size='small' onClick={copy} className='raid-prep-self-start'>{text.copy}</Button>
            <span className='raid-prep-caption raid-prep-muted'>{text.copyHint}</span>
            {status && <p className='raid-prep-body' role='status'>{text[status]}</p>}
        </div>
    );
};

interface RunOption {
    key: string;
    planId?: string;
    build?: string;
    name: string;
    label: string;
}

const general = 'general';

const planOptions = (plans: RaidPlan[], workspaceId: string, characterId: string, { format, text }: Presentation): RunOption[] => plans
    .filter(plan => !plan.cancelled && plan.workspaceId.toString() === workspaceId &&
        (plan.characters.length === 0 || plan.characters.some(id => id.toString() === characterId)))
    .sort((a, b) => new Date(b.plannedAt).getTime() - new Date(a.plannedAt).getTime())
    .map(plan => ({ key: `plan:${plan.id.toString()}`, planId: plan.id.toString(), name: plan.contentName, build: plan.gameBuild?.toString(),
        label: format.fill(text.planOption, { name: plan.contentName, when: format.dateTime(plan.plannedAt) }) }));

const useRunLookup = (workspaceId: Guid, characterId: string, { text }: Presentation) => {
    const [lockouts] = ObservedLockoutsInWorkspace.use({ workspaceId });
    const [timers] = TimersInWorkspace.use({ workspaceId });
    const workspace = workspaceId.toString();
    const lockoutIssue = readIssue(lockouts, text);
    const timerIssue = readIssue(timers, text);
    return {
        lockoutIssue,
        timerIssue,
        observed: lockoutIssue ? undefined : lockouts.data.find(row => row.workspaceId.toString() === workspace && row.id.toString() === characterId),
        timers: timerIssue ? [] : timers.data.filter(timer => timer.workspaceId.toString() === workspace && timer.characterId.toString() === characterId),
    };
};

type RunLookup = ReturnType<typeof useRunLookup>;

const lockoutLines = (run: RunOption | undefined, lookup: RunLookup, view: Presentation, shareable = false): string[] => {
    if (!run) return [view.text.pickRun];
    const { observed, timers, lockoutIssue, timerIssue } = lookup;
    const matching = [...observedLockoutLines(run.name, observed, view, shareable), ...manualLockoutLines(run.name, timers, view, shareable)];
    const issues = [lockoutIssue, timerIssue].filter(issue => issue !== undefined);
    return matching.length || issues.length ? [...matching, ...issues]
        : [`${view.text.noLockout} · ${snapshotAge(observed ?? {}, view)}`];
};

interface CharacterSelection {
    character: CharacterDirectoryEntry;
    run?: RunOption;
}

const usePrepSections = ({ workspaceId, prep, names }: WorkspaceEvidence, { character, run }: CharacterSelection,
    lookup: RunLookup, view: Presentation): EvidenceSection[] => {
    const { text, format } = view;
    const [restock] = RestockInWorkspace.use({ workspaceId });
    const [equipment] = EquipmentInWorkspace.use({ workspaceId });
    const spec = useSpecSnapshot(workspaceId, character.id, view.now);
    const workspace = workspaceId.toString();
    const id = character.id.toString();
    const { query: warnings, policy } = useEquipmentWarnings(workspaceId);
    const level = character.level == null ? text.unknown : format.number(character.level);
    const levelLines = [`${level} · ${snapshotAge({ observedAt: character.lastObservedAt }, view)}`];
    const checklists = (rows: RaidPrepOverview[]) => rows.find(row => row.workspaceId.toString() === workspace)?.checklists
        .filter(({ assignment }) => assignment.characterId.toString() === id && (!assignment.raidPlanId || assignment.raidPlanId.toString() === run?.planId)) ?? [];
    const prepItems = evidenceLines(prep, text, text.noPrep, rows => checklists(rows).flatMap(checklist => shareableChecklistLines(checklist, view)));
    const equipmentRow = (rows: typeof equipment.data) => rows.find(row => row.id.toString() === id);
    const gearEvidence = (rows: typeof equipment.data) => {
        const issue = readIssue(warnings, text);
        return issue ? [issue] : gearLines(equipmentRow(rows)?.equipment, policy, view);
    };
    const cooldowns = (shareable: boolean) => lookup.timerIssue ? [lookup.timerIssue]
        : nonEmpty(cooldownLines(lookup.timers, view, shareable), text.noCooldowns);
    return [
        { title: text.level, lines: levelLines, shareLines: levelLines },
        { title: spec.title, lines: [spec.line] },
        { title: text.lockout, lines: lockoutLines(run, lookup, view), shareLines: lockoutLines(run, lookup, view, true) },
        { title: text.raidPrep, note: text.prepNote,
            lines: evidenceLines(prep, text, text.noPrep, rows => checklists(rows).flatMap(checklist => checklistLines(checklist, names, view))),
            shareLines: prepItems },
        { title: text.restock, note: text.restockNote, lines: evidenceLines(restock, text, text.noRestock, rows => rows
            .find(row => row.workspaceId.toString() === workspace)?.characters
            .filter(row => row.characterId.toString() === id).flatMap(profile => restockLines(profile, names, view)) ?? []) },
        { title: text.gear, note: text.gearNote,
            lines: evidenceLines(equipment, text, text.unknown, rows => [...gearEvidence(rows),
                repairQuoteLabel(equipmentRow(rows)?.repairQuote, view.now, format.locale)]),
            shareLines: evidenceLines(equipment, text, text.unknown, gearEvidence) },
        { title: text.cooldowns, lines: cooldowns(false), shareLines: cooldowns(true) },
    ];
};

const nonEmpty = (lines: string[], fallback: string): string[] => lines.length ? lines : [fallback];

const MoneySection = ({ workspaceId, character, view }: { workspaceId: Guid; character: CharacterDirectoryEntry; view: Presentation }) => {
    const [preferences] = PreferencesForWorkspace.use({ workspaceId });
    const { text, format, now } = view;
    const gold = character.currencyCopper == null ? text.unknown : formatCopper(character.currencyCopper, format.locale);
    const goldAge = snapshotAge({ observedAt: character.currencyObservedAt, completeness: character.currencyCompleteness }, view);
    const reserve = evidenceLines(preferences, text, text.noReserve, rows => rows.filter(row => row.id.toString() === workspaceId.toString()).map(row => {
        const amount = format.fill(text.reserve, { amount: formatCopper(row.reserveCopper, format.locale) });
        const age = row.setAt ? format.fill(text.savedAt, { age: formatRelative(row.setAt, now, format.locale) }) : text.unknownAge;
        return `${amount} · ${age}`;
    }));
    return <Section title={text.money} lines={[`${format.fill(text.gold, { amount: gold })} · ${goldAge}`, ...reserve]} />;
};

const CharacterPrep = ({ character, initialPlanId, ...evidence }: WorkspaceEvidence & { character: CharacterDirectoryEntry; initialPlanId?: string }) => {
    const text = useTranslation(groupRunPrepText);
    const format = useMessageFormat();
    const { raids, workspaceId, now, isDemo } = evidence;
    const ageLimits = useEvidenceAgeLimits();
    const view = { now, text, format, ageLimits };
    const runId = useId();
    const [runKey, setRunKey] = useState(() => initialPlanId ? `plan:${initialPlanId}` : general);
    const id = character.id.toString();
    const lookup = useRunLookup(workspaceId, id, view);
    const planIssue = readIssue(raids, text);
    const instances = new Map(instanceOptions(lookup.observed, lookup.timers).map(name => [instanceKey(name), name]));
    if (!isDemo && !character.isDemo) {
        for (const { note: { key } } of evidence.encounterNotes ?? []) {
            const instance = instanceKey(key.instance);
            if (!instances.has(instance)) instances.set(instance, key.instance);
        }
    }
    const choices: RunOption[] = [
        ...planOptions(planIssue ? [] : raids.data, workspaceId.toString(), id, view),
        ...[...instances.values()].sort().map(name => ({ key: `instance:${instanceKey(name)}`, name,
            label: format.fill(text.instanceOption, { name }) })),
    ];
    const run = choices.find(choice => choice.key === runKey);
    const sections = usePrepSections(evidence, { character, run }, lookup, view);
    const demo = isDemo || character.isDemo;
    const summaryHeading = [text.title, demo ? text.demo : undefined].filter(Boolean).join(' · ');
    const runHelp = runKey !== general && !run ? text.runUnavailable : [planIssue, lookup.lockoutIssue, lookup.timerIssue].find(Boolean);
    return (
        <>
            <div className='raid-prep-field'>
                <label id={`${runId}-label`} htmlFor={runId}>{text.run}</label>
                <Dropdown id={runId} aria-labelledby={`${runId}-label`} aria-describedby={runHelp ? `${runId}-help` : undefined} value={run?.key ?? general}
                    onChange={next => setRunKey(next ?? general)}
                    options={[{ value: general, label: text.noRun }, ...choices.map(choice => ({ value: choice.key, label: choice.label }))]} />
                {runHelp && <span id={`${runId}-help`} className='raid-prep-caption raid-prep-muted'>{runHelp}</span>}
            </div>
            {demo && <Tag className='raid-prep-self-start' severity='secondary' value={text.demo} />}
            {sections.map(section => <Section key={section.title} {...section} />)}
            {!demo && run && evidence.encounterNotes && <EncounterNotesForRun
                rows={evidence.encounterNotes} instance={run.name} build={run.build} />}
            <MoneySection workspaceId={workspaceId} character={character} view={view} />
            <CopySummary key={runKey} heading={summaryHeading} sections={sections} />
            <PrintActions audience={ExportAudience.Private} />
        </>
    );
};

interface GroupRunPrepCardProps extends WorkspaceEvidence {
    roster: PrepRead<CharacterDirectoryEntry>;
    requestedCharacterId?: string;
    requestedPlanId?: string;
}

export const GroupRunPrepCard = ({ roster, requestedCharacterId, requestedPlanId, ...evidence }: GroupRunPrepCardProps) => {
    const text = useTranslation(groupRunPrepText);
    const characterId = useId();
    const [chosen, setChosen] = useState(requestedCharacterId);
    // The live roster excludes archived and linked-away entries. Never use another read to populate this picker.
    const characters = roster.data.filter(row => row.workspaceId.toString() === evidence.workspaceId.toString());
    const character = characters.find(row => row.id.toString() === chosen) ?? characters[0];
    return (
        <Surface as='section' aria-labelledby='group-run-prep' className='raid-prep-card'>
            <div className='raid-prep-form'>
                <h2 id='group-run-prep' className='raid-prep-heading'>{text.title}</h2>
                <p className='raid-prep-body raid-prep-muted'>{text.intro}</p>
                <QueryState {...roster} hasData={roster.hasData} isEmpty={!character} emptyMessage={text.noCharacters}>
                    {character && <>
                        <div className='raid-prep-field'>
                            <label id={`${characterId}-label`} htmlFor={characterId}>{text.character}</label>
                            <Dropdown id={characterId} aria-labelledby={`${characterId}-label`} value={character.id.toString()} onChange={next => { if (next != null) setChosen(next); }}
                                options={characters.map(row => ({ value: row.id.toString(), label: row.name.toString() }))} />
                        </div>
                        <CharacterPrep key={character.id.toString()} character={character} {...evidence}
                            initialPlanId={character.id.toString() === requestedCharacterId ? requestedPlanId : undefined} />
                        {!evidence.isDemo && !character.isDemo && <SoftReservesPanel key={`reserve:${character.id}`} workspaceId={evidence.workspaceId}
                            ownerId={character.id} names={evidence.names} />}
                    </>}
                </QueryState>
            </div>
        </Surface>
    );
};
