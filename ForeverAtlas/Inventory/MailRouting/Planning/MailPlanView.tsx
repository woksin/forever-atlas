// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { Fragment } from 'react';
import { MailPlan } from './Planning';
import { MailCapacityStatus } from './MailCapacityStatus';
import { MailCapacitySummary } from './MailCapacitySummary';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { ItemLabel, itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { AboutNumbers } from '../../../Design/AboutNumbers';
import { DemoChip } from '../../../Design/Planning';
import { PrintActions } from '../../../Design/PrintActions';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import '../../inventory.css';
import './MailPlanView.css';

type Source = MailPlan['sources'][number];
type Line = Source['lines'][number];
type Age = Source['bags'];
type CapacityByDestination = ReadonlyMap<string, number>;

const ready = 0;
const bindingUnknown = 1;
const bound = 2;
const keptForReserve = 5;

/** Localized text of the mail plan. Statuses and keep reasons are indexed by the MailLineStatus and MailKeepReason enums. */
const useMailPlanText = () => {
    const { mail: { plan: text } } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = (value: number) => value.toLocaleString(format.locale ?? 'en-US');

    const keepLabel = (line: Line) => {
        const reason = text.keepReasons[Number(line.keepReason)] ?? '';
        const kept = quantity(line.keptOnSource);
        if (!reason) return format.fill(text.afterKeeping, { kept });
        return line.keepNote
            ? format.fill(text.afterKeepingReasonNote, { kept, reason, note: line.keepNote })
            : format.fill(text.afterKeepingReason, { kept, reason });
    };

    /** The age of one observation. A container that was never observed, or has no date, stays unknown. */
    const ageLabel = (age: Age): string => {
        if (!age.isObserved) return text.ageNever;
        const when = age.observedAt ? format.fill(text.ageObserved, { when: formatRelative(age.observedAt, undefined, format.locale) }) : text.ageNoDate;
        const stale = age.knowledge === 'stale' ? text.ageStale : '';
        return `${when}${stale}${age.completeness === SectionCompleteness.partial ? text.agePartial : ''}`;
    };

    const where = (line: Line) => {
        const inBank = line.quantity - line.inBags;
        if (inBank <= 0) return text.whereBags;
        return line.inBags <= 0 ? text.whereBank : format.fill(text.whereBoth, { bags: quantity(line.inBags), bank: quantity(inBank) });
    };

    return { text, format, quantity, keepLabel, ageLabel, where };
};

const ReserveLocation = ({ line }: { line: Line }) => {
    const { text, format, quantity } = useMailPlanText();
    const bank = line.quantity - line.inBags;
    if (bank <= 0) return text.reserve.bags;
    if (line.inBags <= 0) return text.reserve.bank;
    return format.fill(text.reserve.split, { bags: quantity(line.inBags), bank: quantity(bank) });
};

type PlanText = ReturnType<typeof useMailPlanText>['text'];

/** The status label and whether the line is ready to mail now (routed and the destination's bags have room). */
const lineStatus = (line: Line, capacity: CapacityByDestination, text: PlanText) => {
    const status = Number(line.status);
    const capacityState = capacity.get(line.destinationId.toString()) ?? MailCapacityStatus.unknown;
    const isReady = status === ready && capacityState === MailCapacityStatus.fitsBags;
    let label = text.statuses[status] ?? text.statusUnknown;
    if (status === keptForReserve) label = text.reserve.held;
    if (status === ready && !isReady) label = text.capacity.states[capacityState] ?? text.capacity.states[MailCapacityStatus.unknown];
    return { label, isReady };
};

const MailLineChip = ({ line, capacity }: { line: Line; capacity: CapacityByDestination }) => {
    const { mail: { plan: text } } = useTranslation(inventoryText);
    const { label, isReady } = lineStatus(line, capacity, text);
    return <Tag severity={isReady ? 'success' : 'warn'} value={label} />;
};

const Lines = ({ lines, names, label, capacity, sourceId }: { lines: Line[]; names: ItemNames; label: string; capacity: CapacityByDestination; sourceId: string }) => {
    const [params] = useSearchParams();
    const reveal = useRevealLinkedRow();
    const { text, format, quantity, keepLabel, where } = useMailPlanText();
    return (
        <NativeCardTable observeRows layout='brief' className='mail-plan-table' aria-label={label}>
            <thead>
                <tr>
                    <th scope='col'>{text.headings.item}</th>
                    <th scope='col' className='inventory-table__end'>{text.headings.quantity}</th>
                    <th scope='col'>{text.headings.observedIn}</th>
                    <th scope='col'>{text.headings.destination}</th>
                    <th scope='col'>{text.headings.state}</th>
                </tr>
            </thead>
            <tbody>
                {lines.map(line => {
                    const status = Number(line.status);
                    const reserveLine = status === keptForReserve;
                    const linked = status === ready && params.get('source') === sourceId &&
                        params.get('itemId') === String(line.itemId) && params.get('rule') === String(line.ruleId) &&
                        params.get('destination') === String(line.destinationId);
                    const observedIn = reserveLine ? <ReserveLocation line={line} /> : where(line);
                    const keep = !reserveLine && line.keptOnSource > 0 ? keepLabel(line) : reserveLine ? line.keepNote : undefined;
                    const planNeed = line.neededByPlan != null
                        ? format.fill(line.usesFullPlanNeed ? text.fullPlanNeed : text.neededByPlan, { plan: line.planName, quantity: quantity(line.neededByPlan) }) : undefined;
                    const rule = line.ruleName ? format.fill(text.rule, { name: line.ruleName }) : undefined;
                    return <tr key={`${line.itemId}:${status}`} className={linked ? 'inventory-table__row--linked' : undefined} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                        <th scope='row'><ItemLabel itemId={line.itemId} names={names} /></th>
                        <td className='inventory-table__end'>
                            {quantity(line.quantity)}
                            {!reserveLine && keep && <span className='mail-plan-table__desktop inventory-caption inventory-caption--block'>{keep}</span>}
                            {planNeed && <span className='mail-plan-table__desktop inventory-caption inventory-caption--block'>{planNeed}</span>}
                        </td>
                        <td className='mail-plan-table__details'>
                            <span className='mail-plan-table__desktop'>{observedIn}</span>
                            <details className='mail-plan-table__mobile'>
                                <summary>{text.details}</summary>
                                <p className='inventory-body'>{text.headings.observedIn}: {observedIn}</p>
                                {rule && <p className='inventory-body'>{rule}</p>}
                                {keep && <p className='inventory-body'>{keep}</p>}
                                {planNeed && <p className='inventory-body'>{planNeed}</p>}
                            </details>
                        </td>
                        <td>
                            {line.destinationName}
                            {rule && <span className='mail-plan-table__desktop inventory-caption inventory-caption--block'>{rule}</span>}
                        </td>
                        <td className='mail-plan-table__state'>
                            <MailLineChip line={line} capacity={capacity} />
                            {reserveLine && keep && <span className='mail-plan-table__desktop inventory-caption inventory-caption--block'>{keep}</span>}
                            {line.reason && status !== bindingUnknown && status !== bound && <span className='inventory-caption inventory-caption--block inventory-caption--plain'>{line.reason}</span>}
                            {!reserveLine && line.scopeBlockers && line.scopeBlockers !== line.reason && <span className='inventory-caption inventory-caption--block'>{line.scopeBlockers}</span>}
                        </td>
                    </tr>;
                })}
            </tbody>
        </NativeCardTable>
    );
};

const SourceCard = ({ source, names, capacity }: { source: Source; names: ItemNames; capacity: CapacityByDestination }) => {
    const { text, format, ageLabel } = useMailPlanText();
    const routed = source.lines.filter(line => Number(line.status) === ready);
    const withRoom = (line: Line) => capacity.get(line.destinationId.toString()) === MailCapacityStatus.fitsBags;
    const tables = [
        { title: text.toMail, label: text.toMailAria, lines: routed.filter(withRoom) },
        { title: text.capacity.check, label: text.capacity.checkAria, lines: routed.filter(line => !withRoom(line)) },
        { title: text.notRouted, label: text.notRoutedAria, lines: source.lines.filter(line => Number(line.status) !== ready) },
    ];
    return (
        <Surface as='article' className='inventory-surface'>
            <h3 className='inventory-subtitle'>{source.characterName}</h3>
            <p className='inventory-body inventory-secondary'>{format.fill(text.sourceAges, { bags: ageLabel(source.bags), bank: ageLabel(source.bank) })}</p>
            {(!source.bags.isObserved || !source.bank.isObserved) && (
                <div role='alert'>
                    <Message severity='warn' live={false}
                        text={!source.bags.isObserved && !source.bank.isObserved ? text.neverBoth : !source.bags.isObserved ? text.neverBags : text.neverBank} />
                </div>
            )}
            {tables.filter(table => table.lines.length > 0).map(table => (
                <Fragment key={table.title}>
                    <h4 className='inventory-subtitle'>{table.title}</h4>
                    <Lines sourceId={source.characterId.toString()} lines={table.lines} names={names} capacity={capacity} label={format.fill(table.label, { name: source.characterName })} />
                </Fragment>
            ))}
            {source.lines.length === 0 && <p className='inventory-body inventory-secondary'>{text.noMatch}</p>}
        </Surface>
    );
};

/** The mail plan: per character, what its observed bags and bank hold that a rule sends elsewhere. */
export const MailPlanView = ({ plan, names }: { plan: MailPlan; names: ItemNames }) => {
    const { text, format, quantity, ageLabel, where } = useMailPlanText();
    const lines = plan.sources.flatMap(source => source.lines);
    const anyBindingUnknown = lines.some(line => Number(line.status) === bindingUnknown);
    const destinations = plan.destinationCapacity ?? [];
    const capacity = new Map(destinations.map(destination => [destination.destinationId.toString(), Number(destination.status)] as const));
    const summary = plan.sources.flatMap(source => [
        `${source.characterName} · ${format.fill(text.sourceAges, { bags: ageLabel(source.bags), bank: ageLabel(source.bank) })}`,
        ...source.lines.map(line => `- ${itemName(line.itemId, names)} x${quantity(line.quantity)} · ${where(line)} → ${line.destinationName} · ${lineStatus(line, capacity, text).label}${line.reason && Number(line.status) !== bindingUnknown && Number(line.status) !== bound ? ` · ${line.reason}` : ''}`),
    ]).join('\n');
    return (
        <div className='inventory-stack inventory-stack--roomy'>
            <PrintActions audience={ExportAudience.Private} text={summary} />
            <div className='inventory-row'>
                {plan.isDemo && <DemoChip />}
                <p className='inventory-body inventory-secondary'>
                    {text.explanation}
                </p>
            </div>
            <AboutNumbers summary={text.about}>
                {text.explanationDetails}
                {anyBindingUnknown && <><br /><br />{text.bindingUnknown}</>}
                {destinations.length > 0 && <><br /><br />{text.capacity.note}</>}
            </AboutNumbers>
            {destinations.length > 0 && <MailCapacitySummary destinations={destinations} />}
            {plan.sources.length === 0
                ? <p className='inventory-secondary'>{text.noRules}</p>
                : plan.sources.map(source => <SourceCard key={source.characterId.toString()} source={source} names={names} capacity={capacity} />)}
        </div>
    );
};
