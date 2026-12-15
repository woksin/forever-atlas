// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { DropdownField, InputTextField, TextAreaField } from '@cratis/components/CommandForm';
import type { Guid } from '@cratis/fundamentals';
import { PlannedAltPurpose } from './PlannedAltPurpose';
import { PlanAlt } from './Planning/Planning';
import { RevisePlannedAlt } from './Revising/Revising';
import type { PlannedAlt } from './Shelf/Shelf';
import { plannedAltsText } from './plannedAltsText';

export const altPurposes = {
    [PlannedAltPurpose.bankAlt]: 'bankAlt',
    [PlannedAltPurpose.crafter]: 'crafter',
    [PlannedAltPurpose.farmer]: 'farmer',
    [PlannedAltPurpose.secondMain]: 'secondMain',
    [PlannedAltPurpose.other]: 'other',
} as const;

const altPlanFields = (text: ReturnType<typeof plannedAltsText.forLocale>) => <>
    <InputTextField<PlanAlt> value={command => command.class} title={text.class} required />
    <InputTextField<PlanAlt> value={command => command.race} title={text.race} required />
    <DropdownField<PlanAlt> value={command => command.faction} title={text.faction} required
        options={[{ value: 'Alliance', label: text.alliance }, { value: 'Horde', label: text.horde }]}
        optionValue='value' optionLabel='label' />
    <InputTextField<PlanAlt> value={command => command.realm} title={text.realm} required />
    <DropdownField<PlanAlt> value={command => command.purpose} title={text.purpose} required
        options={Object.entries(altPurposes).map(([value, key]) => ({ value: Number(value), label: text[key] }))}
        optionValue='value' optionLabel='label' />
    <InputTextField<PlanAlt> value={command => command.firstProfession} title={text.firstProfession} />
    <InputTextField<PlanAlt> value={command => command.secondProfession} title={text.secondProfession} />
    <InputTextField<PlanAlt> value={command => command.nameIdea} title={text.nameIdea} />
    <TextAreaField<PlanAlt> value={command => command.note} title={text.note} rows={3} />
</>;

export const AltPlanDialog = ({ workspaceId, plan, close }: { workspaceId: Guid; plan?: PlannedAlt; close: () => void }) => {
    const text = useTranslation(plannedAltsText);
    const actions = { okLabel: text.save, cancelLabel: text.cancel, onSuccess: close, onCancel: close, onClose: close };
    if (!plan) return <CommandDialog<PlanAlt> {...actions} command={PlanAlt} title={text.add}
        initialValues={{ workspaceId, purpose: PlannedAltPurpose.other }}>
        {altPlanFields(text)}
    </CommandDialog>;

    const { class: intendedClass, race, faction, realm, purpose, firstProfession, secondProfession, nameIdea, note } = plan.intent;
    const initialValues = { workspaceId, planId: plan.id, class: intendedClass, race, faction, realm, purpose, firstProfession, secondProfession, nameIdea, note };
    return <CommandDialog<RevisePlannedAlt> {...actions} command={RevisePlannedAlt} title={text.edit} initialValues={initialValues}>
        {altPlanFields(text)}
    </CommandDialog>;
};
