// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useId, useState, type ReactNode } from 'react';
import { Button, Checkbox, Surface, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { completenessLabel, formatRelative } from '../../../Design/format';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { toPlainText } from '../../../Workshop/Production/Plan/shoppingListFormats';
import { RaidPrepBuyOrMake } from '../BuyOrMake/RaidPrepBuyOrMake';
import { SetRaidPrepManualItem } from '../Checking/Checking';
import { RaidPrepPlanCheckView } from '../PlanChecking/RaidPrepPlanCheckView';
import { RaidPrepRestock } from '../Restocking/RaidPrepRestock';
import { RaidPrepChecklistViewModel } from './RaidPrepChecklistViewModel';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidPrepText, raidPrepText } from '../raidPrepText';
import { RaidPrepChecklist, RaidPrepHolding, RaidPrepItemReadiness } from './Readiness';
import '../RaidPrep.css';
import { SubstitutionNeeds, confirmedReplacement, type ReplacementChoices } from '../../../Inventory/Restock/Substitutions/SubstitutionNeeds';
import { substitutionsText } from '../../../Inventory/Restock/Substitutions/substitutionsText';
import { PrintActions } from '../../../Design/PrintActions';

type ChecklistText = RaidPrepText['checklist'];

const holdingDetails = (holding: RaidPrepHolding, now: Date, msg: ChecklistText, locale?: string): string => {
    if (holding.knowledge === 'unknown') return holding.observedAt ? fillTemplate(msg.unknownSeen, { when: formatRelative(holding.observedAt, now, locale) }) : msg.unknownNever;
    const count = holding.quantity == null ? msg.quantityUnknown : fillTemplate(msg.quantityObserved, { count: holding.quantity });
    return fillTemplate(msg.holding, { count, completeness: completenessLabel(holding.completeness, locale), when: formatRelative(holding.observedAt, now, locale), stale: holding.knowledge === 'stale' ? msg.stale : '' });
};

const itemStatus = (item: RaidPrepItemReadiness, msg: ChecklistText): string => {
    if (item.isReady) return msg.ready;
    if (item.canCollectMail) return msg.collectMail;
    if (item.missingQuantity != null) return fillTemplate(msg.missing, { count: item.missingQuantity });
    return msg.notConfirmed;
};

/** The checklist as plain text: each item with its quantities and every holding's location, age and stale mark. */
const checklistSummary = (checklist: RaidPrepChecklist, character: string, raid: string | undefined, now: Date, msg: ChecklistText, locale: string | undefined, substitutions: ReturnType<typeof substitutionsText.forLocale>, names?: ItemNames): string => {
    const { assignment, items, manualChecks, readyCount, totalCount } = checklist;
    return [
        fillTemplate(msg.heading, { character, template: assignment.templateName }),
        fillTemplate(msg.summary, { ready: readyCount, total: totalCount, role: assignment.role ? fillTemplate(msg.role, { role: assignment.role }) : '', raid: raid ? ` · ${raid}` : msg.noRaid }),
        ...items.flatMap(item => [
            `- ${itemName(item.itemId, isItemIdLabel(item.itemId, item.itemName) ? names : undefined, item.itemName)} ${fillTemplate(msg.itemLine, { id: item.itemId, status: itemStatus(item, msg) })}`,
            `    ${fillTemplate(msg.quantities, { required: item.requiredQuantity, observed: item.observedQuantity ?? msg.unknown, confirmed: item.freshUsableQuantity > 0 ? item.freshUsableQuantity : msg.noneConfirmed })}`,
            ...item.holdings.map(holding => `    ${fillTemplate(msg.holdingLine, { location: (msg.locations as Record<string, string>)[holding.location], details: holdingDetails(holding, now, msg, locale) })}`),
        ]),
        ...(checklist.substitutions ?? []).map(need => `- ${need.group.name} · ${fillTemplate(substitutions.stock,
            { target: need.target, stock: need.observedQuantity ?? substitutions.unknown, shortfall: need.shortfall ?? substitutions.unknown })}`),
        ...(manualChecks.length > 0 ? [msg.manualChecks, ...manualChecks.map(check => `[${check.isChecked ? 'x' : ' '}] ${check.text}`)] : []),
    ].join('\n');
};

const ChecklistItem = ({ workspaceId, item, now, names }: { workspaceId: Guid; item: RaidPrepItemReadiness; now: Date; names?: ItemNames }) => {
    const { checklist: msg } = useTranslation(raidPrepText);
    const { locale } = useMessageFormat();
    return (
    <li className='raid-prep-item'>
        <p className='raid-prep-strong'><ItemLabel itemId={item.itemId} fallback={item.itemName} names={isItemIdLabel(item.itemId, item.itemName) ? names : undefined} /> {fillTemplate(msg.itemLine, { id: item.itemId, status: itemStatus(item, msg) })}</p>
        <p className='raid-prep-body'>{fillTemplate(msg.quantities, { required: item.requiredQuantity, observed: item.observedQuantity ?? msg.unknown, confirmed: item.freshUsableQuantity > 0 ? item.freshUsableQuantity : msg.noneConfirmed })}</p>
        <ul className='raid-prep-list'>
            {item.holdings.map(holding => (
                <li key={holding.location} className='raid-prep-body raid-prep-muted'>
                    {fillTemplate(msg.holdingLine, { location: (msg.locations as Record<string, string>)[holding.location], details: holdingDetails(holding, now, msg, locale) })}
                </li>
            ))}
        </ul>
        {item.missingQuantity != null && item.missingQuantity > 0 && <WhereToGetIt workspaceId={workspaceId} itemId={item.itemId} />}
    </li>
    );
};

const MissingItemsExport = ({ checklist, names, choices }: { checklist: RaidPrepChecklist; names?: ItemNames; choices: ReplacementChoices }) => {
    const { checklist: msg } = useTranslation(raidPrepText);
    const listId = useId();
    const [status, setStatus] = useState('');
    const text = toPlainText([...checklist.items.flatMap(item => item.missingQuantity != null && item.missingQuantity > 0
        ? [{ itemId: item.itemId, name: `${itemName(item.itemId, isItemIdLabel(item.itemId, item.itemName) ? names : undefined, item.itemName)} (#${item.itemId})`, quantity: item.missingQuantity }]
        : []), ...(checklist.substitutions ?? []).flatMap(need => {
            const confirmed = confirmedReplacement(need, choices);
            return confirmed ? [{ ...confirmed, name: `${itemName(confirmed.itemId, names)} (#${confirmed.itemId})` }] : [];
        })]);
    if (!text) return null;
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text);
            setStatus(msg.copied);
        } catch {
            setStatus(msg.copyFailed);
        }
    };
    return (
        <div className='raid-prep-stack raid-prep-stack--small raid-prep-stack--start'>
            <ExportNotice audience={ExportAudience.Private} />
            <div className='raid-prep-field raid-prep-field--fill'>
                <label htmlFor={listId}>{msg.shoppingList}</label>
                <TextArea id={listId} value={text} readOnly rows={3} aria-describedby={`${listId}-help`} />
                <span id={`${listId}-help`} className='raid-prep-caption raid-prep-muted'>{msg.shoppingHelp}</span>
            </div>
            <Button size='small' variant='outline' onClick={copy}>{msg.copy}</Button>
            {status && <p className='raid-prep-text' role='status'>{status}</p>}
        </div>
    );
};

interface ChecklistViewProps {
    workspaceId: Guid; checklist: RaidPrepChecklist; character: string; raid?: string; now: Date; names?: ItemNames; canRestock: boolean;
    encounterNotes?: ReactNode;
}

export const RaidPrepChecklistView = withViewModel<RaidPrepChecklistViewModel, ChecklistViewProps>(RaidPrepChecklistViewModel, ({
    viewModel: checklistState, props: { workspaceId, checklist, character, raid, now, names, canRestock, encounterNotes } }) => {
    const { checklist: msg } = useTranslation(raidPrepText);
    const substitutionLabels = useTranslation(substitutionsText);
    const [choices, setChoices] = useState<ReplacementChoices>({});
    const choose = (key: string, item?: number) => setChoices(previous => {
        const next = { ...previous };
        if (item === undefined) delete next[key];
        else next[key] = item;
        return next;
    });
    const titleId = useId();
    const { locale } = useMessageFormat();
    const [command, setValues] = SetRaidPrepManualItem.use();
    const { assignment, items, manualChecks, readyCount, totalCount } = checklist;
    const setChecked = (itemIndex: number, isChecked: boolean) => {
        setValues({ workspaceId, assignmentId: assignment.id, itemIndex, isChecked });
        return checklistState.setChecked(command, msg.manualFailure);
    };

    return (
        <Surface as='article' aria-labelledby={titleId} className='raid-prep-card'>
            <div className='raid-prep-form'>
                <h3 className='raid-prep-subheading' id={titleId}>{fillTemplate(msg.heading, { character, template: assignment.templateName })}</h3>
                <p className='raid-prep-body'>{fillTemplate(msg.summary, { ready: readyCount, total: totalCount, role: assignment.role ? fillTemplate(msg.role, { role: assignment.role }) : '', raid: raid ? ` · ${raid}` : msg.noRaid })}</p>
                {canRestock && assignment.items.length > 0 && <RaidPrepPlanCheckView workspaceId={workspaceId} assignmentId={assignment.id} />}
                {items.length > 0 && <ul className='raid-prep-list'>
                    {items.map(item => <ChecklistItem workspaceId={workspaceId} item={item} key={item.itemId} now={now} names={names} />)}
                </ul>}
                {!!checklist.substitutions?.length && <SubstitutionNeeds workspaceId={workspaceId} characterId={assignment.characterId}
                    needs={checklist.substitutions} names={names} choices={choices} onChoice={choose} />}
                {canRestock && assignment.items.length > 0 && <RaidPrepBuyOrMake key={assignment.id.toString()}
                    workspaceId={workspaceId} assignmentId={assignment.id} />}
                {manualChecks.length > 0 && (
                    <fieldset className='raid-prep-fieldset'>
                        <legend className='raid-prep-legend'>{msg.manualChecks}</legend>
                        <div className='raid-prep-stack raid-prep-stack--tight'>
                            {manualChecks.map(check => <Checkbox key={check.index} label={check.text} checked={check.isChecked} disabled={checklistState.busy}
                                onChange={checked => setChecked(check.index, checked)} />)}
                        </div>
                    </fieldset>
                )}
                {checklistState.error && <Message severity='error' text={checklistState.error} />}
                {canRestock && assignment.items.length > 0 && <RaidPrepRestock workspaceId={workspaceId} assignment={assignment} />}
                {encounterNotes}
                <MissingItemsExport checklist={checklist} names={names} choices={choices} />
                <PrintActions audience={ExportAudience.Private} text={checklistSummary(checklist, character, raid, now, msg, locale, substitutionLabels, names)} />
            </div>
        </Surface>
    );
});
