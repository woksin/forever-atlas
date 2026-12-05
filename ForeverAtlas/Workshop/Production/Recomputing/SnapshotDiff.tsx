// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { List, ListItem, Typography } from '@mui/material';
import { basisLabel } from '../../../Design/Planning';
import { PlanPreview } from '../Previewing/Previewing';

type Snapshot = PlanPreview['snapshot'];

const price = (copper: number | null | undefined) => copper == null ? 'unknown' : `${copper}c`;

// Compare the sequence in each category, so a different execution order is visible too.
const evidence = ({ plan, reagents, catalogVersion, outputItemId, outputName, outputQuantity }: Snapshot) => [
    ['Catalog', [catalogVersion]],
    ['Result', [`${plan.recipeName || `Recipe #${plan.recipeId}`} · ${plan.quantity} planned crafts · ${outputQuantity ?? 'unknown'} × ${outputName || 'unknown output'}${outputItemId ? ` (#${outputItemId})` : ''} · ${plan.status}`]],
    ['Crafter', [`${plan.producerName || 'Unknown'}${plan.producerId ? ` (${plan.producerId})` : ''} · ${plan.producerReason}`]],
    ['Cost estimate', [`New spend ${price(plan.newSpendCopper)} · Known spend ${price(plan.knownSpendCopper)} · Economic cost ${price(plan.economicCostCopper)}`]],
    ['Purchase', plan.shopping.map(line => `${line.quantity} × ${line.name} (#${line.itemId}) · ${basisLabel(line.source)} · ${price(line.unitCopper)} each / ${price(line.totalCopper)} total · Listed: ${line.availableQuantity ?? 'unknown'} · Unpriced: ${line.unknownRemainder}${line.observedAt ? ` · Price observed ${new Date(line.observedAt).toLocaleString()}` : ''} · ${line.note}`)],
    ['Transfer', plan.transfers.map(line => `${line.quantity} × ${line.name} (#${line.itemId}) · ${line.fromName} (${line.fromCharacterId}) to ${line.toName} · ${line.knowledge} · ${line.isSameFaction ? 'Same faction' : 'Faction check needed'} · ${line.note}`)],
    ['Craft', plan.craftSteps.map(step => `${step.crafts} × ${step.recipeName} (#${step.recipeId}) · ${step.crafterName || 'Unknown'}${step.crafterId ? ` (${step.crafterId})` : ''} · ${step.isIntermediate ? 'Intermediate' : 'Final'} · ${step.note}`)],
    ['Reagent', reagents.map(line => `${line.quantity} × ${line.name} (#${line.itemId})`)],
    ['Blocker', plan.blockers],
    ['Assumption', plan.assumptions],
] as const;

export const SnapshotDiff = ({ previous, next }: { previous: Snapshot; next: Snapshot }) => {
    const nextEvidence = evidence(next);
    const differences = evidence(previous).flatMap(([kind, before], category) => {
        const after = nextEvidence[category][1];
        return Array.from({ length: Math.max(before.length, after.length) }, (_, index) => ({ kind, index, before: before[index], after: after[index] }))
            .filter(change => change.before !== change.after);
    });
    return differences.length ? (
        <List disablePadding aria-label='Changes to the saved snapshot'>
            {differences.map(({ kind, index, before, after }) => <ListItem key={`${kind}:${index}`} sx={{ display: 'block' }}>
                <Typography variant='subtitle2'>{before === undefined ? 'Added' : after === undefined ? 'Removed' : 'Changed'}: {kind}</Typography>
                {before !== undefined && <Typography variant='body2' color='text.secondary'>Saved: {before}</Typography>}
                {after !== undefined && <Typography variant='body2'>Preview: {after}</Typography>}
            </ListItem>)}
        </List>
    ) : <Typography variant='body2'>No visible step or estimate changes; the stored evidence differs.</Typography>;
};
