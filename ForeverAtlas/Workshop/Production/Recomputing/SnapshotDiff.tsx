// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { basisLabel } from '../../../Design/Planning';
import { PlanPreview } from '../Previewing/Previewing';
import { useProductionPlanNote } from '../useProductionPlanNote';
import '../../workshop.css';

type Snapshot = PlanPreview['snapshot'];

const useWorkshopText = () => useTranslation(workshopText);

type Format = ReturnType<typeof useMessageFormat>;

// Compare the sequence in each category, so a different execution order is visible too.
const evidence = ({ plan, reagents, catalogVersion, outputItemId, outputName, outputQuantity }: Snapshot, all: ReturnType<typeof useWorkshopText>, format: Format, note = (text: string) => text) => {
    const text = { ...all.diff, planner: all.planner };
    const price = (copper: number | null | undefined) => copper == null ? text.unknown : `${copper}c`;
    const id = (value: unknown) => value ? ` (${value})` : '';
    return [
        [text.kind.catalog, [catalogVersion]],
        [text.kind.result, [format.fill(text.result, {
            recipe: plan.recipeName || format.fill(all.saved.recipeFallback, { id: plan.recipeId }),
            quantity: plan.quantity, outputQuantity: outputQuantity ?? text.unknown, output: outputName || text.unknownOutput,
            outputId: outputItemId ? ` (#${outputItemId})` : '', status: plan.status,
        })]],
        [text.kind.crafter, [format.fill(text.crafter, { name: plan.producerName || text.planner.unknown, id: id(plan.producerId), reason: note(plan.producerReason) })]],
        [text.kind.cost, [format.fill(text.cost, { newSpend: price(plan.newSpendCopper), knownSpend: price(plan.knownSpendCopper), economic: price(plan.economicCostCopper) })]],
        [text.kind.purchase, plan.shopping.map(line => format.fill(text.purchase, {
            quantity: line.quantity, name: line.name, itemId: line.itemId, source: basisLabel(line.source, format.locale),
            unit: price(line.unitCopper), total: price(line.totalCopper), listed: line.availableQuantity ?? text.unknown, unpriced: line.unknownRemainder,
            observed: line.observedAt ? format.fill(text.priceObserved, { time: format.dateTime(line.observedAt) }) : '', note: note(line.note),
        }))],
        [text.kind.transfer, plan.transfers.map(line => format.fill(text.transfer, {
            quantity: line.quantity, name: line.name, itemId: line.itemId, from: line.fromName, fromId: String(line.fromCharacterId), to: line.toName,
            knowledge: line.knowledge, faction: line.isSameFaction ? text.planner.sameFaction : text.factionCheck, note: note(line.note),
        }))],
        [text.kind.craft, plan.craftSteps.map(step => format.fill(text.craftStep, {
            crafts: step.crafts, recipe: step.recipeName, recipeId: step.recipeId, crafter: step.crafterName || text.planner.unknown, id: id(step.crafterId),
            kind: step.isIntermediate ? text.planner.intermediate : text.planner.final, note: note(step.note),
        }))],
        [text.kind.reagent, reagents.map(line => `${line.quantity} × ${line.name} (#${line.itemId})`)],
        [text.kind.blocker, plan.blockers.map(note)],
        [text.kind.assumption, plan.assumptions.map(note)],
    ] as const;
};

export const SnapshotDiff = ({ previous, next }: { previous: Snapshot; next: Snapshot }) => {
    const all = useWorkshopText();
    const text = all.diff;
    const format = useMessageFormat();
    const note = useProductionPlanNote();
    const nextEvidence = evidence(next, all, format);
    const differences = evidence(previous, all, format).flatMap(([kind, before], category) => {
        const after = nextEvidence[category][1];
        return Array.from({ length: Math.max(before.length, after.length) }, (_, index) => ({ kind, category, index, before: before[index], after: after[index] }))
            .filter(change => change.before !== change.after);
    });
    if (!differences.length) return <p className='workshop-text'>{text.none}</p>;

    const savedDisplay = evidence(previous, all, format, note);
    const previewDisplay = evidence(next, all, format, note);
    return (
        <ul className='workshop-list' aria-label={text.ariaLabel}>
            {differences.map(({ kind, category, index, before, after }) => <li key={`${kind}:${index}`} className='workshop-list__item'>
                <p className='workshop-subheading'>{format.fill(text.kindLine, { change: before === undefined ? text.added : after === undefined ? text.removed : text.changed, kind })}</p>
                {before !== undefined && <p className='workshop-text workshop-text--secondary'>{format.fill(text.savedLine, { text: savedDisplay[category][1][index] })}</p>}
                {after !== undefined && <p className='workshop-text'>{format.fill(text.previewLine, { text: previewDisplay[category][1][index] })}</p>}
            </li>)}
        </ul>
    );
};
