// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Tag, type TagProps } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { HeadlineBasis } from './headline';
import { Activity, Gold, Plan, eligibilityColors, riskClass } from './adviceTypes';
import { ActivityActions } from '../../Actions/ActivityActions';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { StatedDefaults } from '../../../Design/HeadlineCard';
import { Money, NoteList, Panel, formatSignedCopper } from '../../../Design/Planning';
import { minimumAlternativeGainPercent } from '../../../Design/clearAlternatives';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../todayText';
import { InstanceCapSummary, useInstanceCapText } from '../../../Agenda/Instances';
import { useCalmPreference } from '../../Calm/calmTodayPreferences';
import { calmText } from '../../Calm/calmText';
import { useActivityText, useActivityTitles } from './useActivityText';
import { useAdviceNote, useScoreComponentText } from '../useAdviceNote';
import { useMailCollectionText } from './useMailCollectionText';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import './ActivityViews.css';

const tagSeverities: Record<string, NonNullable<TagProps['severity']>> = { success: 'success', warning: 'warn', default: 'secondary' };

/**
 * The entity-card buttons for a row that carries ids (B-402). A row with no id shows plain text: nothing is guessed from the title.
 * The item card falls back to `Item #id` for an item the catalog never observed.
 */
export const RowEntityCards = ({ itemId, characterId, characterName, title }: { itemId?: number | null; characterId?: { toString(): string } | null; characterName?: string | null; title: string }) => (
    <>
        {itemId != null && <EntityCardTrigger entity={{ kind: 'item', id: itemId.toString() }} name={title} />}
        {characterId != null && characterName && <EntityCardTrigger entity={{ kind: 'character', id: characterId.toString() }} name={characterName} />}
    </>
);

/** A gold range is always shown as low to high with its middle, never as one confident number. */
export const GoldRangeText = ({ gold, basis, unknownReason }: { gold: Gold | undefined; basis: string | undefined; unknownReason?: string }) => {
    const { gold: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    return gold
        ? (
            <span title={basis}>
                {gold.lowCopper === gold.highCopper
                    ? <>{signed(gold.midCopper)} <span className='activity-views__caption'>{text.pointEstimate}</span></>
                    : <>{formatRange(signed(gold.lowCopper), signed(gold.highCopper), format.locale)} <span className='activity-views__caption'>{format.fill(text.middle, { mid: signed(gold.midCopper) })}</span></>}
            </span>
        )
        : <span title={unknownReason}>{text.unknown}</span>;
};

/** Calm Today mode drops urgency colours: every chip is neutral. */
const ChipTag = (props: TagProps) => {
    const { enabled } = useCalmPreference();
    return <Tag {...props} severity={enabled ? 'secondary' : props.severity} />;
};

export const EligibilityChip = ({ eligibility }: { eligibility: string }) => {
    const { eligibility: labels } = useTranslation(todayText);
    const token = Object.prototype.hasOwnProperty.call(eligibilityColors, eligibility) ? eligibility : 'blocked';
    return <ChipTag severity={tagSeverities[eligibilityColors[token]]} value={labelOf(labels, token)} />;
};

export const ActivityChips = ({ activity }: { activity: Activity }) => {
    const { activity: text, confidence } = useTranslation(todayText);
    return (
        <div className='activity-views__chips'>
            <EligibilityChip eligibility={activity.eligibility} />
            <ChipTag severity='secondary' value={labelOf(confidence, activity.confidence)} />
            {activity.contentAffectedBy.length > 0 && <span title={text.affectedByContentHint}><ChipTag severity='warn' value={text.affectedByContent} /></span>}
            {activity.hasStaleInputs && <ChipTag severity='warn' value={text.staleInput} />}
            {activity.evidence.some(evidence => evidence.isFixture) && <ChipTag severity='warn' value={text.fixtureData} />}
            {activity.onFrontier && <span title={text.bestTradeOffHint}><ChipTag severity='info' value={text.bestTradeOff} /></span>}
            {activity.isBookmarked && <ChipTag severity='contrast' value={text.bookmarked} />}
            {activity.inPlan && <ChipTag severity='contrast' value={text.inPlan} />}
            {activity.supersededByKey && <ChipTag severity='secondary' value={text.superseded} />}
        </div>
    );
};

const Fact = ({ label, children }: { label: string; children: ReactNode }) => (
    <div className='activity-views__fact'>
        <div className='activity-views__fact-label'>{label}</div>
        <div>{children}</div>
    </div>
);

export interface HeroProps {
    activity: Activity;
    comparison: readonly string[];
    basis: HeadlineBasis;
    /** The server's one-sentence rule for each default that replaced an empty input. */
    statedDefaults?: readonly string[];
    /** The next ranked actions; choosing one makes it the headline. */
    alternatives: Activity[];
    onChoose: (key: string) => void;
    onEvidence: () => void;
}

const BasisLine = ({ basis }: { basis: HeadlineBasis }) => {
    const { hero: text } = useTranslation(todayText);
    const format = useMessageFormat();
    return (
        <p className='activity-views__basis'>
            {basis.kind === 'example' ? text.basisExample
                : basis.kind === 'scan' ? format.fill(text.basisScan, { time: formatRelative(basis.at, undefined, format.locale) })
                    : text.basisNoScan}
        </p>
    );
};

/** The next action: what to do, the outcome range, the time, the risk and why it ranks first. */
export const HeroAction = ({ activity, comparison, basis, statedDefaults, alternatives, onChoose, onEvidence }: HeroProps) => {
    const { hero: text, risk } = useTranslation(todayText);
    const format = useMessageFormat();
    const { forActivity: displayFor } = useActivityText();
    const display = displayFor(activity);
    return (
        <Surface as='section' className='activity-views__hero' aria-label={text.ariaLabel}>
            <span className='activity-views__hero-label'>{text.title}</span>
            <h2 className='activity-views__hero-title'>{display.title}<RowEntityCards itemId={activity.itemId} characterId={activity.characterId} characterName={activity.characterName} title={display.title} /></h2>
            <p className='activity-views__headline-value' title={display.goldBasis ?? display.goldUnknownReason}>
                {activity.gold ? formatSignedCopper(activity.gold.midCopper, format.locale) : text.valueUnknown}
            </p>
            <BasisLine basis={basis} />
            <StatedDefaults sentences={statedDefaults} />
            <ActivityChips activity={activity} />
            <div className='activity-views__facts'>
                <Fact label={text.expectedOutcome}><GoldRangeText gold={activity.gold} basis={display.goldBasis} unknownReason={display.goldUnknownReason} /></Fact>
                <Fact label={text.time}>{format.fill(text.minutes, { count: activity.minutes })}</Fact>
                <Fact label={text.risk}><span title={display.riskReason}>{risk[riskClass(activity.risk)]}</span></Fact>
                {activity.costCopper > 0 && <Fact label={text.cashFirst}><Money copper={activity.costCopper} /></Fact>}
            </div>
            <div className='activity-views__actions'>
                {activity.link && <AtlasLinkButton variant='solid' size='small' to={activity.link}>{format.fill(text.openIn, { module: activity.module })}</AtlasLinkButton>}
                <Button variant='outline' size='small' label={text.evidence} onClick={onEvidence} />
            </div>
            <details className='activity-views__reasons'>
                <summary>{text.moreReasons}</summary>
                <p className='activity-views__text'><strong>{text.why}</strong> {display.why}</p>
                <p className='activity-views__muted'>{display.goldBasis ?? display.goldUnknownReason}</p>
                <p className='activity-views__muted'>{format.fill(text.riskReason, { reason: display.riskReason })}</p>
                {comparison.map(line => <p key={line} className='activity-views__muted'>{line}</p>)}
            </details>
            {alternatives.length > 0 && (
                <div className='activity-views__alternatives'>
                    <span className='activity-views__hero-label'>{text.alternatives}</span>
                    <ul className='activity-views__alternative-list'>
                        {alternatives.map(alternative => {
                            const title = displayFor(alternative).title;
                            return (
                                <li key={alternative.key}>
                                    <button type='button' className='activity-views__alternative' aria-label={format.fill(text.makeHeadline, { title })} onClick={() => onChoose(alternative.key)}>
                                        <span className='activity-views__alternative-title'>{title}</span>
                                        <span>{alternative.gold ? formatSignedCopper(alternative.gold.midCopper, format.locale) : text.valueUnknown}</span>
                                    </button>
                                </li>
                            );
                        })}
                    </ul>
                </div>
            )}
            {alternatives.length === 0 && activity.gold && <p className='activity-views__muted'>{format.fill(text.noClearAlternative, { threshold: minimumAlternativeGainPercent })}</p>}
        </Surface>
    );
};

/** Nothing is ranked: one plain line and the one thing to do about it. */
export const HeadlineEmpty = () => {
    const { hero: text } = useTranslation(todayText);
    return (
        <Surface as='section' className='activity-views__hero' aria-label={text.ariaLabel}>
            <p className='activity-views__text'>{text.emptyMessage}</p>
            <AtlasLinkButton variant='solid' size='small' to='/welcome'>{text.emptyAction}</AtlasLinkButton>
        </Surface>
    );
};

/** The ranked list. Blocked and verify-first rows stay visible with their state instead of disappearing. */
export const ActivityTable = ({ activities, onSelect }: { activities: Activity[]; onSelect: (key: string) => void }) => {
    const { table: text, kind: kindLabels, risk, hero } = useTranslation(todayText);
    const format = useMessageFormat();
    const { forActivity: displayFor } = useActivityText();
    const cap = useInstanceCapText();
    const calm = useCalmPreference().enabled;
    const { due, overdue } = useTranslation(calmText);
    // Calm mode words a deadline coarsely (date and minutes only), never as a ticking countdown.
    const calmDeadline = (deadline: Date | string) => new Date(deadline).getTime() <= Date.now() ? overdue
        : format.fill(due, { time: new Date(deadline).toLocaleString(format.locale, { dateStyle: 'short', timeStyle: 'short' }) });
    return (
        <NativeCardTable layout='brief' aria-label={text.ariaLabel} regionClassName='activity-views__table-region'>
            <thead>
                <tr>
                    <th scope='col'>{text.rank}</th>
                    <th scope='col'>{text.action}</th>
                    <th scope='col'>{text.kind}</th>
                    <th scope='col'>{text.expectedOutcome}</th>
                    <th scope='col' className='activity-views__end'>{text.time}</th>
                    <th scope='col'>{text.risk}</th>
                    <th scope='col' className='activity-views__end'>{text.score}</th>
                    <th scope='col' />
                </tr>
            </thead>
            <tbody>
                {activities.map(activity => {
                    const display = displayFor(activity);
                    return (
                        <tr key={activity.key}>
                            <td>{activity.rank}</td>
                            <td className='native-card-table__title'>
                                <p className='activity-views__row-title'>{display.title}<RowEntityCards itemId={activity.itemId} characterId={activity.characterId} characterName={activity.characterName} title={display.title} /></p>
                                {activity.kind === 'instance-cap' && <p className='activity-views__row-note'>{cap.range(activity.instanceCap)}</p>}
                                {activity.mailCollection && <p className='activity-views__row-note'>{display.why}</p>}
                                {calm && activity.deadline && <p className='activity-views__row-note'>{calmDeadline(activity.deadline)}</p>}
                                <ActivityChips activity={activity} />
                            </td>
                            <td>{labelOf(kindLabels, activity.kind)}</td>
                            <td><GoldRangeText gold={activity.gold} basis={display.goldBasis} unknownReason={display.goldUnknownReason} /></td>
                            <td className='activity-views__end'>{format.fill(hero.minutes, { count: activity.minutes })}</td>
                            <td>{risk[riskClass(activity.risk)]}</td>
                            <td className='activity-views__end'>{activity.eligibility === 'blocked' ? '—' : format.number(activity.score, 2)}</td>
                            <td className='activity-views__end native-card-table__action'><Button size='small' variant='ghost' label={text.evidence} onClick={() => onSelect(activity.key)} /></td>
                        </tr>
                    );
                })}
            </tbody>
        </NativeCardTable>
    );
};

const useVerifyFirstNotes = (notes: Plan['verifyFirst'], activities: Activity[]) => {
    const cap = useInstanceCapText();
    const translate = useAdviceNote();
    const capNotes = new Set(activities.filter(activity => activity.kind === 'instance-cap').flatMap(activity =>
        activity.prerequisites.map(row => (row.resolution ?? row.label).text)));
    return notes.map(note => note.key === 'advice.instance-verify-entry' && capNotes.has(note.text) ? cap.text.verify : translate(note));
};

/** The plan opens with what to do first; the later steps open on request. */
const firstPlanSteps = 4;

/** The steps chosen for the time budget, with a fallback per step and what has to be verified first. */
export const SessionPlanPanel = ({ plan, activities }: { plan: Plan; activities: Activity[] }) => {
    const { plan: text, placed } = useTranslation(todayText);
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const note = useAdviceNote(useActivityTitles(activities));
    const verifyFirst = useVerifyFirstNotes(plan.verifyFirst, activities);
    const [showsAll, setShowsAll] = useState(false);
    const steps = showsAll ? plan.steps : plan.steps.slice(0, firstPlanSteps);
    const mailTitles = new Map(activities.flatMap(activity => activity.mailCollection && activity.characterName
        ? [[activity.key, mail.title(activity.characterName)] as const] : []));
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    const hasFallback = plan.steps.some(step => step.fallbackKey || step.fallbackTitle);
    return (
        <Panel
            title={format.fill(text.title, { planned: plan.plannedMinutes, available: plan.availableMinutes })}
            aside={<Tag severity='secondary' value={plan.method === 'exact' ? text.exact : text.greedy} />}
        >
            {plan.steps.length === 0
                ? <p className='activity-views__muted'>{text.nothingFits}</p>
                : (
                    <NativeCardTable layout='brief' aria-label={text.ariaLabel}>
                        <thead>
                            <tr>
                                <th scope='col'>{text.start}</th>
                                <th scope='col'>{text.step}</th>
                                <th scope='col'>{text.expectedOutcome}</th>
                                <th scope='col'>{text.placed}</th>
                                {hasFallback && <th scope='col'>{text.fallback}</th>}
                            </tr>
                        </thead>
                        <tbody>
                            {steps.map(step => {
                                const title = mailTitles.get(step.key) ?? note(step.title);
                                const fallback = (step.fallbackKey ? mailTitles.get(step.fallbackKey) : undefined)
                                    ?? (step.fallbackTitle ? note(step.fallbackTitle) : text.noAlternative);
                                return (
                                    <tr key={step.key}>
                                        <td>{format.fill(text.startAt, { minute: step.startMinute })}</td>
                                        <td className='native-card-table__title'>{title}<RowEntityCards itemId={step.itemId} characterId={step.characterId} characterName={step.characterName} title={title} /> <span className='activity-views__caption'>{format.fill(text.stepMinutes, { minutes: step.minutes })}</span></td>
                                        <td><GoldRangeText gold={step.gold} basis={step.gold ? note(step.gold.basis) : undefined} unknownReason={text.noReturnEstimate} /></td>
                                        <td>{labelOf(placed, step.placedBecause)}</td>
                                        {hasFallback && <td>{fallback}</td>}
                                    </tr>
                                );
                            })}
                        </tbody>
                    </NativeCardTable>
                )}
            {plan.steps.length > firstPlanSteps && <div><Button size='small' variant='outline' aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)}
                label={format.fill(showsAll ? text.showFewer : text.showAll, { count: showsAll ? firstPlanSteps : plan.steps.length })} /></div>}
            {plan.steps.length > 0 && (
                <p className='activity-views__muted activity-views__note-after'>
                    {plan.midCopper == null
                        ? text.noGoldTotal
                        : format.fill(text.sum, { range: formatRange(signed(plan.lowCopper ?? 0), signed(plan.highCopper ?? 0), format.locale), mid: signed(plan.midCopper) })}
                    {plan.stepsWithoutEstimate > 0 && ` ${format.fill(text.withoutEstimate, { count: plan.stepsWithoutEstimate })}`}
                </p>
            )}
            <NoteList title={text.verifyFirst} notes={verifyFirst} severity='warning' />
            <NoteList title={text.notes} notes={plan.notes.map(note)} severity='info' />
        </Panel>
    );
};

export interface EvidenceDrawerProps {
    workspaceId: Guid;
    activity: Activity | undefined;
    evaluatedAt: Date | undefined;
    modelVersion: string;
    onClose: () => void;
    onChanged: () => void;
}

/** Everything a suggestion rests on: prerequisites, score terms, sources with timestamps, assumptions and the actions. */
export const EvidenceDrawer = ({ workspaceId, activity, evaluatedAt, modelVersion, onClose, onChanged }: EvidenceDrawerProps) => {
    const { drawer: text, hero, risk } = useTranslation(todayText);
    const format = useMessageFormat();
    const scoreComponent = useScoreComponentText();
    const { forActivity: displayFor } = useActivityText();
    const display = activity && displayFor(activity);
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    return (
        <Dialog title={display?.title ?? ''} placement='end' width='min(520px, 100vw)' visible={!!activity} buttons={null} dismissable
            initialFocus={DialogInitialFocus.Content} closeAriaLabel={text.close} onClose={() => onClose()}>
            {activity && display && (
                <div className='activity-views__drawer'>
                    <ActivityChips activity={activity} />
                    <p className='activity-views__text'>{display.why}</p>
                    <ActivityCapEvidence activity={activity} />
                    <span className='activity-views__caption'>
                        {format.fill(text.reason, { code: activity.reasonCode, model: modelVersion, time: formatRelative(evaluatedAt, undefined, format.locale), module: activity.module })}
                    </span>

                    <hr className='activity-views__rule' />
                    <h6 className='activity-views__heading'>{text.outcomeHeading}</h6>
                    <p className='activity-views__text'>{text.expectedOutcome} <GoldRangeText gold={activity.gold} basis={display.goldBasis} unknownReason={display.goldUnknownReason} /></p>
                    <p className='activity-views__muted'>{display.goldBasis ?? display.goldUnknownReason}</p>
                    <p className='activity-views__text'>{format.fill(text.timeAndRisk, { minutes: activity.minutes, risk: risk[riskClass(activity.risk)], reason: display.riskReason })}</p>
                    {activity.costCopper > 0 && <p className='activity-views__text'>{format.fill(text.cashFirst, { amount: signed(activity.costCopper) })}</p>}
                    {activity.deadline && <p className='activity-views__text'>{format.fill(text.deadline, { time: format.dateTime(activity.deadline) })}</p>}

                    <ActivityPrerequisites activity={activity} />

                    <hr className='activity-views__rule' />
                    <h6 className='activity-views__heading'>{format.fill(text.score, { score: format.number(activity.score, 2) })}</h6>
                    <NativeCardTable aria-label={text.scoreTerms}>
                        <thead>
                            <tr>
                                <th scope='col'>{text.term}</th>
                                <th scope='col' className='activity-views__end'>{text.rawPerHour}</th>
                                <th scope='col' className='activity-views__end'>{text.rank}</th>
                                <th scope='col' className='activity-views__end'>{text.weight}</th>
                                <th scope='col' className='activity-views__end'>{text.adds}</th>
                            </tr>
                        </thead>
                        <tbody>
                            {activity.components.map(component => (
                                <tr key={component.name}>
                                    <td>{scoreComponent.name(component.name)}{component.note ? ` (${scoreComponent.note(component.note)})` : ''}</td>
                                    <td className='activity-views__end'>
                                        {component.rawPerHour == null ? '—' : component.name === 'gold-per-hour' ? signed(Math.round(component.rawPerHour)) : format.number(component.rawPerHour, 1)}
                                    </td>
                                    <td className='activity-views__end'>{format.number(component.normalized, 2)}</td>
                                    <td className='activity-views__end'>{format.number(component.weight, 2)}</td>
                                    <td className='activity-views__end'>{format.number(component.contribution, 2)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </NativeCardTable>
                    <span className='activity-views__caption'>
                        {text.goldPerHourNote}
                    </span>

                    <hr className='activity-views__rule' />
                    <h6 className='activity-views__heading'>{text.sources}</h6>
                    <ActivityLogEvidence activity={activity} evaluatedAt={evaluatedAt} />
                    {activity.contentAffectedBy.map(affect => (
                        <span key={affect.factId.toString()} className='activity-views__caption activity-views__block'>
                            {format.fill(affect.isFixture ? text.contentChangeFixture : text.contentChange, { time: format.dateTime(affect.effectiveAt) })}
                        </span>
                    ))}
                    <NoteList title={text.assumptions} notes={display.assumptions} severity='info' />

                    <hr className='activity-views__rule' />
                    <h6 className='activity-views__heading'>{text.actions}</h6>
                    <ActivityActions workspaceId={workspaceId} activityKey={activity.key} suggestionTitle={activity.title.text}
                        occurrenceKey={activity.occurrenceKey} isBookmarked={activity.isBookmarked} onChanged={onChanged} />
                    {activity.link && <AtlasLinkButton size='small' variant='outline' to={activity.link} className='activity-views__open'>{format.fill(hero.openIn, { module: activity.module })}</AtlasLinkButton>}
                    <div className='activity-views__open'><Button variant='ghost' label={text.close} onClick={onClose} /></div>
                </div>
            )}
        </Dialog>
    );
};

const ActivityCapEvidence = ({ activity }: { activity: Activity }) => activity.kind === 'instance-cap'
    ? <InstanceCapSummary estimate={activity.instanceCap} /> : null;

const ActivityPrerequisites = ({ activity }: { activity: Activity }) => {
    const { drawer: text } = useTranslation(todayText);
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    const note = useAdviceNote();
    const instanceCheck = activity.kind === 'instance-cap';
    const prerequisites = instanceCheck ? activity.prerequisites.filter(row =>
        row.label.key !== 'advice.instance-entry-required' || row.resolution?.key !== 'advice.instance-verify-entry') : activity.prerequisites;
    return (
        <>
            {instanceCheck && <p className='activity-views__text'>{cap.text.verify}</p>}
            {prerequisites.length > 0 && (
                <>
                    <hr className='activity-views__rule' />
                    <h6 className='activity-views__heading'>{text.prerequisites}</h6>
                    {prerequisites.map(prerequisite => (
                        <div key={prerequisite.label.text}>
                            <p className='activity-views__text'>
                                {format.fill(text.prerequisite, { state: prerequisite.state === 'satisfied' ? text.met : prerequisite.state === 'unknown' ? text.unknown : text.notMet, label: note(prerequisite.label) })}
                            </p>
                            {prerequisite.resolution && <span className='activity-views__caption'>{note(prerequisite.resolution)}</span>}
                        </div>
                    ))}
                </>
            )}
        </>
    );
};

const ActivityLogEvidence = ({ activity, evaluatedAt }: { activity: Activity; evaluatedAt?: Date }) => {
    const { drawer: text } = useTranslation(todayText);
    const mail = useMailCollectionText();
    const format = useMessageFormat();
    const note = useAdviceNote();
    if (activity.kind === 'instance-cap') return <InstanceCapLogEvidence activity={activity} />;
    const mailCollection = activity.mailCollection;
    return activity.evidence.map(evidence => {
        const mailLine = mailCollection && mail.evidence(mailCollection, evaluatedAt, evidence.detail.key);
        const key = `${evidence.source}-${evidence.detail.text}`;
        if (mailLine) return <p key={key} className='activity-views__text'>{mailLine}</p>;
        const detail = note(evidence.detail);
        return (
            <div key={key}>
                <p className='activity-views__text'>
                    {format.fill(text.source, { source: evidence.source, type: evidence.factType })}{evidence.isFixture ? text.fixtureFlag : ''}{evidence.isStale ? text.staleFlag : ''}
                </p>
                <span className='activity-views__caption'>
                    {evidence.observedAt
                        ? format.fill(text.observed, { detail, time: format.dateTime(evidence.observedAt), relative: formatRelative(evidence.observedAt, undefined, format.locale) })
                        : format.fill(text.noObservationTime, { detail })}
                </span>
                {evidence.link && (
                    <div className='activity-views__caption'>
                        <a className='activity-views__link' href={evidence.link} target='_blank' rel='noopener noreferrer'>{text.sourceLink}</a>
                    </div>
                )}
            </div>
        );
    });
};

const InstanceCapLogEvidence = ({ activity }: { activity: Activity }) => {
    const { drawer: text } = useTranslation(todayText);
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    const note = useAdviceNote();
    const source = activity.instanceCap?.logSource ? cap.source(activity.instanceCap.logSource) : cap.text.noLog;
    return <>{activity.evidence.map(evidence => {
        const type = evidence.factType === 'manual' ? cap.text.manual : evidence.factType === 'fixture' ? cap.text.fixture : cap.text.estimated;
        const detail = evidence.detail.key === 'advice.instance-no-evidence' || evidence.detail.key === 'advice.instance-entry-evidence'
            ? undefined : note(evidence.detail);
        return <span key={`${evidence.source}-${evidence.detail.text}`} className='activity-views__caption'>
            {format.fill(text.source, { source, type })}{evidence.isFixture ? text.fixtureFlag : ''}{evidence.isStale ? text.staleFlag : ''}
            {evidence.observedAt && ` · ${format.instant(evidence.observedAt)}`}
            {detail && ` · ${detail}`}
        </span>;
    })}</>;
};
