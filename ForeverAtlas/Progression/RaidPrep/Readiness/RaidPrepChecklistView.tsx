// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useId, useState, type ReactNode } from 'react';
import { Alert, Box, Button, Checkbox, FormControlLabel, Paper, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { completenessLabel, formatRelative } from '../../../Design/format';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { toPlainText } from '../../../Workshop/Production/Plan/shoppingListFormats';
import { SetRaidPrepManualItem } from '../Checking/Checking';
import { RaidPrepRestock } from '../Restocking/RaidPrepRestock';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidPrepText, raidPrepText } from '../raidPrepText';
import { RaidPrepChecklist, RaidPrepHolding, RaidPrepItemReadiness } from './Readiness';
import { panelPadding } from '../../../Design/responsive';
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
    <Box component='li' sx={{ mb: 1 }}>
        <Typography fontWeight={600}><ItemLabel itemId={item.itemId} fallback={item.itemName} names={isItemIdLabel(item.itemId, item.itemName) ? names : undefined} /> {fillTemplate(msg.itemLine, { id: item.itemId, status: itemStatus(item, msg) })}</Typography>
        <Typography variant='body2'>{fillTemplate(msg.quantities, { required: item.requiredQuantity, observed: item.observedQuantity ?? msg.unknown, confirmed: item.freshUsableQuantity > 0 ? item.freshUsableQuantity : msg.noneConfirmed })}</Typography>
        <Box component='ul' sx={{ pl: 2.5, m: 0 }}>
            {item.holdings.map(holding => (
                <Typography component='li' key={holding.location} variant='body2' color='text.secondary'>
                    {fillTemplate(msg.holdingLine, { location: (msg.locations as Record<string, string>)[holding.location], details: holdingDetails(holding, now, msg, locale) })}
                </Typography>
            ))}
        </Box>
        {item.missingQuantity != null && item.missingQuantity > 0 && <WhereToGetIt workspaceId={workspaceId} itemId={item.itemId} />}
    </Box>
    );
};

const MissingItemsExport = ({ checklist, names, choices }: { checklist: RaidPrepChecklist; names?: ItemNames; choices: ReplacementChoices }) => {
    const { checklist: msg } = useTranslation(raidPrepText);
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
        <Stack spacing={1} alignItems='flex-start'>
            <ExportNotice audience={ExportAudience.Private} />
            <TextField multiline fullWidth size='small' label={msg.shoppingList} value={text}
                helperText={msg.shoppingHelp}
                slotProps={{ input: { readOnly: true } }} />
            <Button size='small' variant='outlined' onClick={copy}>{msg.copy}</Button>
            {status && <Typography role='status'>{status}</Typography>}
        </Stack>
    );
};

export const RaidPrepChecklistView = ({ workspaceId, checklist, character, raid, now, names, canRestock, encounterNotes }: {
    workspaceId: Guid; checklist: RaidPrepChecklist; character: string; raid?: string; now: Date; names?: ItemNames; canRestock: boolean;
    encounterNotes?: ReactNode;
}) => {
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
    const runner = useCommandRunner();
    const [command, setValues] = SetRaidPrepManualItem.use();
    const { assignment, items, manualChecks, readyCount, totalCount } = checklist;
    const setChecked = (itemIndex: number, isChecked: boolean) => runner.run(() => {
        setValues({ workspaceId, assignmentId: assignment.id, itemIndex, isChecked });
        return command.execute();
    }, msg.manualFailure);

    return (
        <Paper component='article' aria-labelledby={titleId} variant='outlined' sx={{ p: panelPadding }}>
            <Stack spacing={1.5}>
                <Typography component='h3' variant='h3' id={titleId}>{fillTemplate(msg.heading, { character, template: assignment.templateName })}</Typography>
                <Typography variant='body2'>{fillTemplate(msg.summary, { ready: readyCount, total: totalCount, role: assignment.role ? fillTemplate(msg.role, { role: assignment.role }) : '', raid: raid ? ` · ${raid}` : msg.noRaid })}</Typography>
                {items.length > 0 && <Box component='ul' sx={{ pl: 2.5, m: 0 }}>
                    {items.map(item => <ChecklistItem workspaceId={workspaceId} item={item} key={item.itemId} now={now} names={names} />)}
                </Box>}
                {!!checklist.substitutions?.length && <SubstitutionNeeds workspaceId={workspaceId} characterId={assignment.characterId}
                    needs={checklist.substitutions} names={names} choices={choices} onChoice={choose} />}
                {manualChecks.length > 0 && (
                    <Box component='fieldset' sx={{ m: 0, p: 1.5, border: 1, borderColor: 'divider', borderRadius: 1, minWidth: 0 }}>
                        <Typography component='legend' variant='subtitle2'>{msg.manualChecks}</Typography>
                        <Stack>
                            {manualChecks.map(check => <FormControlLabel key={check.index} label={check.text} control={
                                <Checkbox checked={check.isChecked} disabled={runner.busy} onChange={(_, checked) => setChecked(check.index, checked)} />
                            } />)}
                        </Stack>
                    </Box>
                )}
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
                {canRestock && assignment.items.length > 0 && <RaidPrepRestock workspaceId={workspaceId} assignment={assignment} />}
                {encounterNotes}
                <MissingItemsExport checklist={checklist} names={names} choices={choices} />
                <PrintActions audience={ExportAudience.Private} text={checklistSummary(checklist, character, raid, now, msg, locale, substitutionLabels, names)} />
            </Stack>
        </Paper>
    );
};
