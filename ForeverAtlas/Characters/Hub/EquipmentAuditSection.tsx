// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { QueryState } from '../../Design/QueryState';
import { EquipmentInWorkspace } from '../Roster/Detail/EquipmentQuery';
import type { EquippedSlot, EquipmentSection, RepairQuote } from '../Roster/Detail/EquipmentQuery';
import { formatDurability, lowestDurability, observedDurability } from '../Equipment/Audit/equipmentAudit';
import { defaultRepairThreshold, parseEnchantSlots, parseRepairThreshold, readEquipmentAuditPreferences, saveEquipmentAuditPreferences } from '../Equipment/Audit/equipmentPreferences';
import type { EquipmentAuditPreferences } from '../Equipment/Audit/equipmentPreferences';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../charactersText';
import { HubProps, HubRows, HubSection } from './HubSection';
import { freshnessOf } from './freshness';
import { repairQuoteLabel } from '../Equipment/Audit/repairQuote';

type AuditText = CharactersText['hub']['equipment'];
type Format = ReturnType<typeof useMessageFormat>;

const auditSlots = (slots: readonly number[], text: AuditText, format: Format): string =>
    slots.map(slot => format.fill(text.slot, { slot })).join(', ');

interface AuditPreferencesProps {
    workspaceId: string;
    saved: EquipmentAuditPreferences;
    onSaved: (preferences: EquipmentAuditPreferences) => void;
}

const AuditPreferences = ({ workspaceId, saved, onSaved }: AuditPreferencesProps) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [threshold, setThreshold] = useState(String(saved.repairThreshold));
    const [enchantSlots, setEnchantSlots] = useState(saved.enchantSlots.join(', '));
    const [saveFailed, setSaveFailed] = useState(false);
    const repairThreshold = parseRepairThreshold(threshold);
    const parsedSlots = parseEnchantSlots(enchantSlots);

    return (
        <Box component='form' sx={{ display: 'grid', gap: 1 }} onSubmit={event => {
            event.preventDefault();
            if (repairThreshold === undefined || parsedSlots === undefined) return;
            const preferences = { repairThreshold, enchantSlots: parsedSlots };
            try {
                saveEquipmentAuditPreferences(workspaceId, preferences);
                onSaved(preferences);
                setSaveFailed(false);
            } catch {
                setSaveFailed(true);
            }
        }}>
            <Typography variant='caption' color='text.secondary'>{text.preferencesNote}</Typography>
            <TextField size='small' label={text.repairThreshold} value={threshold}
                onChange={event => setThreshold(event.target.value)} error={repairThreshold === undefined}
                helperText={format.fill(text.repairHelp, { default: defaultRepairThreshold })} slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 3 } }} />
            <TextField size='small' label={text.enchantSlots} value={enchantSlots}
                onChange={event => setEnchantSlots(event.target.value)} error={parsedSlots === undefined}
                helperText={text.enchantHelp} slotProps={{ htmlInput: { maxLength: 128 } }} />
            <Button type='submit' size='small' sx={{ justifySelf: { sm: 'start' } }} disabled={repairThreshold === undefined || parsedSlots === undefined}>{text.save}</Button>
            {saveFailed && <Typography variant='caption' color='error' role='alert'>{text.saveFailed}</Typography>}
        </Box>
    );
};

const DurabilityAudit = ({ slots, threshold }: { slots: readonly EquippedSlot[]; threshold: number }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const durability = observedDurability(slots);
    const lowest = lowestDurability(durability);
    const below = durability.filter(slot => slot.percent < threshold);
    const belowLabels = below.map(slot => format.fill(text.slotDurability, { slot: slot.slot, percent: formatDurability(slot.percent, format.locale) }));
    return <>
        <Typography variant='body2'>{format.fill(text.lowestDurability, { value: lowest === undefined ? text.unknown : formatDurability(lowest, format.locale) })}</Typography>
        <Typography variant='body2'>{format.fill(text.belowThreshold, { threshold, slots: belowLabels.join(', ') || text.noneObserved })}</Typography>
    </>;
};

const EnchantAudit = ({ slots, selected }: { slots: readonly EquippedSlot[]; selected: readonly number[] }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    if (selected.length === 0) return <Typography variant='body2'>{text.noSlotsSelected}</Typography>;
    const checks = slots.filter(slot => selected.includes(slot.slot));
    const missing = checks.filter(slot => slot.enchantId === 0).map(slot => slot.slot);
    const unknown = checks.filter(slot => slot.enchantId == null).map(slot => slot.slot);
    return <>
        <Typography variant='body2'>{format.fill(text.missingEnchants, { slots: auditSlots(missing, text, format) || text.noneConfirmed })}</Typography>
        {unknown.length > 0 && <Typography variant='caption' color='text.secondary'>{format.fill(text.enchantNotObserved, { slots: auditSlots(unknown, text, format) })}</Typography>}
    </>;
};

const ObservedEquipment = ({ slots }: { slots: readonly EquippedSlot[] }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    return (
        <Box component='details'>
            <Typography component='summary' variant='body2'>{text.observedSlots}</Typography>
            <HubRows label={text.observedSlots}>
                {slots.map(({ slot, itemId, itemLevel, enchantId, durabilityCurrent, durabilityMaximum }) => <Typography component='li' variant='body2' key={slot}>
                    {format.fill(text.slotLine, { slot, item: itemId })}{itemLevel != null && format.fill(text.itemLevel, { level: itemLevel })}{enchantId != null && enchantId > 0 && format.fill(text.enchantId, { id: enchantId })}
                    {durabilityCurrent != null && durabilityMaximum != null && format.fill(text.durabilityPoints, { current: durabilityCurrent, maximum: durabilityMaximum })}
                </Typography>)}
            </HubRows>
        </Box>
    );
};

const EquipmentAudit = ({ workspaceId, equipment, repairQuote }: { workspaceId: string; equipment?: EquipmentSection; repairQuote?: RepairQuote }) => {
    const { hub: { equipment: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [preferences, setPreferences] = useState(() => readEquipmentAuditPreferences(workspaceId));
    const slots = equipment?.slots ?? [];
    const empty = equipment?.emptySlots;
    return (
        <HubSection title={text.title} freshness={freshnessOf(equipment?.observedAt, equipment?.completeness)}
            observedAt={equipment?.observedAt} howToImport={text.howToImport}
            footer={<>
                <Typography variant='body2'>{repairQuoteLabel(repairQuote, new Date(), format.locale)}</Typography>
                <AuditPreferences workspaceId={workspaceId} saved={preferences} onSaved={setPreferences} />
            </>}>
            {equipment?.completeness === SectionCompleteness.partial && <Typography variant='caption' color='text.secondary'>{text.partial}</Typography>}
            <DurabilityAudit slots={slots} threshold={preferences.repairThreshold} />
            <Typography variant='body2'>{format.fill(text.emptySlots, { slots: empty == null ? text.unknown : auditSlots(empty, text, format) || text.noneObserved })}</Typography>
            <EnchantAudit slots={slots} selected={preferences.enchantSlots} />
            {slots.length > 0 && <ObservedEquipment slots={slots} />}
        </HubSection>
    );
};

export const EquipmentAuditSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = EquipmentInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const character = result.data.find(row => row.id.toString() === characterId);
    return <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
        <EquipmentAudit key={workspaceId} workspaceId={workspaceId} equipment={character?.equipment} repairQuote={character?.repairQuote} />
    </QueryState>;
};
