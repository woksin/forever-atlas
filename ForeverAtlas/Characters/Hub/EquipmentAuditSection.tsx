// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Button, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { QueryState } from '../../Design/QueryState';
import { EquipmentInWorkspace } from '../Roster/Detail/EquipmentQuery';
import type { EquippedSlot, EquipmentSection } from '../Roster/Detail/EquipmentQuery';
import { formatDurability, lowestDurability, observedDurability } from '../Equipment/Audit/equipmentAudit';
import { defaultRepairThreshold, parseEnchantSlots, parseRepairThreshold, readEquipmentAuditPreferences, saveEquipmentAuditPreferences } from '../Equipment/Audit/equipmentPreferences';
import type { EquipmentAuditPreferences } from '../Equipment/Audit/equipmentPreferences';
import { HubProps, HubRows, HubSection } from './HubSection';
import { freshnessOf } from './freshness';

const auditSlots = (slots: readonly number[]): string => slots.map(slot => `Slot ${slot}`).join(', ');

interface AuditPreferencesProps {
    workspaceId: string;
    saved: EquipmentAuditPreferences;
    onSaved: (preferences: EquipmentAuditPreferences) => void;
}

const AuditPreferences = ({ workspaceId, saved, onSaved }: AuditPreferencesProps) => {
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
            <Typography variant='caption' color='text.secondary'>Preferences for this workspace, stored in this browser.</Typography>
            <TextField size='small' label='Repair threshold preference (%)' value={threshold}
                onChange={event => setThreshold(event.target.value)} error={repairThreshold === undefined}
                helperText={`Whole percentage from 0 to 100. Default: ${defaultRepairThreshold}%.`} slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 3 } }} />
            <TextField size='small' label='Slots that should be enchanted' value={enchantSlots}
                onChange={event => setEnchantSlots(event.target.value)} error={parsedSlots === undefined}
                helperText='Comma-separated slot numbers (0–30). Leave blank to check no slots.' slotProps={{ htmlInput: { maxLength: 128 } }} />
            <Button type='submit' size='small' sx={{ justifySelf: 'start' }} disabled={repairThreshold === undefined || parsedSlots === undefined}>Save preferences</Button>
            {saveFailed && <Typography variant='caption' color='error' role='alert'>Could not save preferences in this browser.</Typography>}
        </Box>
    );
};

const DurabilityAudit = ({ slots, threshold }: { slots: readonly EquippedSlot[]; threshold: number }) => {
    const durability = observedDurability(slots);
    const lowest = lowestDurability(durability);
    const below = durability.filter(slot => slot.percent < threshold);
    const belowLabels = below.map(slot => `Slot ${slot.slot} (${formatDurability(slot.percent)})`);
    return <>
        <Typography variant='body2'>Lowest observed durability: {lowest === undefined ? 'Unknown' : formatDurability(lowest)}</Typography>
        <Typography variant='body2'>Below {threshold}%: {belowLabels.join(', ') || 'None observed'}</Typography>
    </>;
};

const EnchantAudit = ({ slots, selected }: { slots: readonly EquippedSlot[]; selected: readonly number[] }) => {
    if (selected.length === 0) return <Typography variant='body2'>Missing enchants: No slots selected</Typography>;
    const checks = slots.filter(slot => selected.includes(slot.slot));
    const missing = checks.filter(slot => slot.enchantId === 0).map(slot => slot.slot);
    const unknown = checks.filter(slot => slot.enchantId == null).map(slot => slot.slot);
    return <>
        <Typography variant='body2'>Missing enchants: {auditSlots(missing) || 'None confirmed'}</Typography>
        {unknown.length > 0 && <Typography variant='caption' color='text.secondary'>Enchant not observed: {auditSlots(unknown)}</Typography>}
    </>;
};

const ObservedEquipment = ({ slots }: { slots: readonly EquippedSlot[] }) => (
    <Box component='details'>
        <Typography component='summary' variant='body2'>Observed equipped slots</Typography>
        <HubRows label='Observed equipped slots'>
            {slots.map(({ slot, itemId, itemLevel, enchantId }) => <Typography component='li' variant='body2' key={slot}>
                Slot {slot} · Item {itemId}{itemLevel != null && ` · Item level ${itemLevel}`}{enchantId != null && enchantId > 0 && ` · Enchant ID ${enchantId}`}
            </Typography>)}
        </HubRows>
    </Box>
);

const EquipmentAudit = ({ workspaceId, equipment }: { workspaceId: string; equipment?: EquipmentSection }) => {
    const [preferences, setPreferences] = useState(() => readEquipmentAuditPreferences(workspaceId));
    const slots = equipment?.slots ?? [];
    const empty = equipment?.emptySlots;
    return (
        <HubSection title='Equipment audit' freshness={freshnessOf(equipment?.observedAt, equipment?.completeness)}
            observedAt={equipment?.observedAt} howToImport='Log in with the addon enabled, then export and import again to audit equipped gear.'
            footer={<AuditPreferences workspaceId={workspaceId} saved={preferences} onSaved={setPreferences} />}>
            {equipment?.completeness === SectionCompleteness.partial && <Typography variant='caption' color='text.secondary'>Partial equipment observation.</Typography>}
            <DurabilityAudit slots={slots} threshold={preferences.repairThreshold} />
            <Typography variant='body2'>Observed empty slots: {empty == null ? 'Unknown' : auditSlots(empty) || 'None observed'}</Typography>
            <EnchantAudit slots={slots} selected={preferences.enchantSlots} />
            {slots.length > 0 && <ObservedEquipment slots={slots} />}
        </HubSection>
    );
};

export const EquipmentAuditSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = EquipmentInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const equipment = result.data.find(character => character.id.toString() === characterId)?.equipment;
    return <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
        <EquipmentAudit key={workspaceId} workspaceId={workspaceId} equipment={equipment} />
    </QueryState>;
};
