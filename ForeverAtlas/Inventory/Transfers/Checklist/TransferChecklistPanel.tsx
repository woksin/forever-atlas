// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { TransferChecklistForItem, TransferNeedsForRecipient, type TransferChecklist, type TransferChecklistForItemParameters } from './Checklist';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { AuctionatorShoppingExport } from '../../../Workshop/Production/Plan/AuctionatorShoppingExport';
import { checklistText } from './checklistText';

const useChecklistDescription = (plan: TransferChecklist, to: string, names: ItemNames) => {
    const labels = useTranslation(checklistText);
    const format = useMessageFormat();
    const now = new Date(plan.evaluatedAt);
    const age = (value: Date | string | null | undefined) => value && new Date(value) <= now
        ? format.fill(labels.aged, { date: format.instant(value), age: formatRelative(value, now, format.locale) })
        : labels.unknown;
    const item = itemName(plan.need.itemId, names, plan.need.itemName ?? undefined);
    const { quantity, restock, goal, craft } = plan.need;
    const target = format.fill(labels.target, { to, item, target: quantity, restock, goal, craft });
    const heading = plan.isDemo ? format.fill(labels.demo, { target }) : target;
    const status = (labels.status as Readonly<Record<string, string>>)[plan.status] ?? labels.noPlan;
    const counts = plan.shortfall == null ? undefined : format.fill(labels.stock, {
        held: plan.localQuantity ?? labels.unknown, shortfall: plan.shortfall, planned: plan.plannedQuantity,
        remaining: plan.shortfall - plan.plannedQuantity,
    });
    const evidence = [
        format.fill(labels.inventory, { bags: age(plan.recipientBags.observedAt), bank: age(plan.recipientBank.observedAt) }),
        format.fill(labels.bags, { free: plan.recipientSpace.knowledge === 'known' ? plan.recipientSpace.freeSlots ?? labels.unknown : labels.unknown,
            age: age(plan.recipientSpace.observedAt), stackAge: plan.stackSizeObservedAt ? age(plan.stackSizeObservedAt) : labels.noStackSize }),
    ];
    if (plan.mailObservedAt) evidence.push(format.fill(labels.mail, { age: age(plan.mailObservedAt) }));
    const steps = plan.steps.map(step => {
        const from = step.sourceName;
        const send = format.fill(labels.send, { from, count: step.quantity, item, to });
        const lines = step.fromBank > 0 ? [format.fill(labels.pickup, { from, count: step.fromBank, item }), send] : [send];
        if (step.quantity > step.fromBank) lines.push(format.fill(labels.sourceBags, { age: age(step.bagsObservedAt) }));
        if (step.fromBank > 0) lines.push(format.fill(labels.sourceBank, { age: age(step.bankObservedAt) }),
            format.fill(labels.pickupSpace, { age: age(step.pickupSpaceObservedAt) }));
        return { id: step.sourceId.toString(), lines };
    });
    return { heading, status, counts, evidence, steps, warning: labels.warning };
};

const ChecklistResult = ({ plan, recipient, names }: { plan: TransferChecklist; recipient: string; names: ItemNames }) => {
    const { heading, status, counts, evidence, steps, warning } = useChecklistDescription(plan, recipient, names);
    const remaining = (plan.shortfall ?? 0) - plan.plannedQuantity;
    const copy = [heading, status, counts, ...evidence, warning,
        ...steps.map(({ lines }, index) => `${index + 1}. ${lines.join('\n   ')}`)].filter(Boolean).join('\n');
    return <>
        <Typography variant='subtitle2'>{heading}</Typography>
        <Typography variant='body2'>{status}</Typography>
        {counts && <Typography variant='body2'>{counts}</Typography>}
        {evidence.map(line => <Typography key={line} variant='body2' color='text.secondary'>{line}</Typography>)}
        {steps.length > 0 && <>
            <Alert severity='warning' variant='outlined'>{warning}</Alert>
            <Box component='ol' sx={{ my: 0, pl: 3 }}>
                {steps.map(({ id, lines }) => <Box component='li' key={id} sx={{ mb: 1 }}>
                    {lines.map(line => <Typography key={line} variant='body2'>{line}</Typography>)}
                </Box>)}
            </Box>
            <PrintActions audience={ExportAudience.Private} text={copy} print={false} />
        </>}
        {remaining > 0 && plan.status !== 'checkMail' && <AuctionatorShoppingExport
            lines={[{ itemId: plan.need.itemId, name: plan.need.itemName ?? '', quantity: remaining }]}
            names={names} listName='Forever Atlas Transfer' />}
    </>;
};

const ItemChecklist = ({ request, recipient, names }: { request: TransferChecklistForItemParameters; recipient: string; names: ItemNames }) => {
    const labels = useTranslation(checklistText);
    const [result, refresh] = TransferChecklistForItem.use(request);
    const plan = result.hasData && result.data ? result.data : undefined;
    return <>
        <Box><Button size='small' onClick={() => { refresh(request); }} disabled={result.isPerforming}>{labels.refresh}</Button></Box>
        <QueryState {...result} isEmpty={!plan} emptyMessage={labels.noPlan}>
            {!result.isPerforming && plan && <ChecklistResult plan={plan} recipient={recipient} names={names} />}
        </QueryState>
    </>;
};

const RecipientTargets = ({ workspaceId, recipientId, recipient, names }: { workspaceId: Guid; recipientId: Guid; recipient: string; names: ItemNames }) => {
    const labels = useTranslation(checklistText);
    const [selectedItemId, setSelectedItemId] = useState('');
    const [result] = TransferNeedsForRecipient.use({ workspaceId, recipientId });
    const item = result.data.find(need => need.itemId.toString() === selectedItemId);
    return <QueryState {...result} isEmpty={result.data.length === 0} emptyMessage={labels.noNeeds}>
        <TextField select size='small' label={labels.item} value={item ? selectedItemId : ''}
            onChange={event => setSelectedItemId(event.target.value)}>
            {result.data.map(need => <MenuItem key={need.itemId} value={need.itemId.toString()}>
                {itemName(need.itemId, names, need.itemName ?? undefined)}
            </MenuItem>)}
        </TextField>
        {item && <ItemChecklist key={item.itemId} request={{ workspaceId, recipientId, itemId: item.itemId }} recipient={recipient} names={names} />}
    </QueryState>;
};

export const TransferChecklistPanel = ({ workspaceId, characters, names }: { workspaceId: Guid; characters: CharacterNames; names: ItemNames }) => {
    const labels = useTranslation(checklistText);
    const [recipientId, setRecipientId] = useState('');
    const recipient = characters.options.find(option => option.id === recipientId);
    return <Panel title={labels.title}>
        <Typography variant='body2' color='text.secondary'>{labels.intro}</Typography>
        <TextField select size='small' label={labels.character} value={recipient?.id ?? ''}
            onChange={event => setRecipientId(event.target.value)} disabled={characters.options.length === 0}>
            {characters.options.map(option => <MenuItem key={option.id} value={option.id}>
                {option.name} · {option.id.slice(0, 8)}
            </MenuItem>)}
        </TextField>
        {recipient && <RecipientTargets key={recipient.id} workspaceId={workspaceId} recipientId={Guid.parse(recipient.id)} recipient={recipient.name} names={names} />}
    </Panel>;
};
