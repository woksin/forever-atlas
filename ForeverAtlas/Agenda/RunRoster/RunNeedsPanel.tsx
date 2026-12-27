// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, NumberInput } from '@cratis/components/Common';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { RunSheet } from './Listing/RunRosterBook';
import { useSlotChoices } from './RunRosterForms';
import type { RunRole } from './RunRole';
import { RunSlotStatus } from './RunSlotStatus';
import { missingRoles } from './runNeeds';
import { runRosterText } from './runRosterText';

/** Counts per role, and a text to copy that asks for the rest. The text never holds names or notes, and nothing is stored. */
export const RunNeedsPanel = ({ sheet, date }: { sheet: RunSheet; date: string }) => {
    const text = useTranslation(runRosterText).needs;
    const { roles } = useSlotChoices();
    const fieldId = useId();
    const [wanted, setWanted] = useState<Partial<Record<RunRole, number | null>>>({});
    const [copied, setCopied] = useState<{ value: string; status: string }>();
    const count = (role: RunRole, status: RunSlotStatus) =>
        sheet.slots.filter(slot => slot.details.role === role && slot.details.status === status).length;
    const needs = roles.map(({ value, label }) => ({
        role: value, label, confirmed: count(value, RunSlotStatus.confirmed), asked: count(value, RunSlotStatus.asked), wanted: wanted[value] ?? null,
    }));
    const missing = missingRoles(needs);
    const value = missing && fillTemplate(text.message, { instance: sheet.details.instance, date, missing });
    const hasWanted = needs.some(need => need.wanted !== null);

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(value);
            setCopied({ value, status: text.copied });
        } catch {
            setCopied({ value, status: text.copyFailed });
        }
    };

    return <section className='agenda-stack agenda-stack--tight run-needs' aria-labelledby={`${fieldId}-title`}>
        <h4 id={`${fieldId}-title`} className='agenda-heading agenda-heading--minor'>{text.heading}</h4>
        <p className='agenda-text agenda-secondary'>{text.help}</p>
        <div className='agenda-fields'>
            {needs.map(need => <div key={need.role} className='labeled-field'>
                <label htmlFor={`${fieldId}-${need.role}`}>{need.label}</label>
                <NumberInput id={`${fieldId}-${need.role}`} value={need.wanted} min={0} max={40} maximumFractionDigits={0} useGrouping={false}
                    onChange={next => setWanted(current => ({ ...current, [need.role]: next }))}
                    description={fillTemplate(text.counts, { confirmed: need.confirmed, asked: need.asked })} />
            </div>)}
        </div>
        {value && <>
            <ShareableTextPreview value={value} />
            <div><Button size='small' variant='outline' onClick={() => void copy()}>{text.copy}</Button></div>
        </>}
        <p className='agenda-text' role='status'>{value ? copied?.value === value && copied.status : hasWanted && text.full}</p>
    </section>;
};
