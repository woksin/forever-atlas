import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Checkbox, FormControlLabel, Stack, Typography } from '@mui/material';
import { useNow } from '../../../Agenda/useNow';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../progressionShared';
import { gearTargetText } from '../Targets/gearTargetText';
import { SimulatorEquipmentForCharacter } from './SimulatorExport';
import { simulatorExportText } from './simulatorExportText';

// WoWSims EquipmentSpec order; cosmetic slots and ammo are not part of that format.
const simulatorSlots = [1, 2, 3, 15, 5, 9, 10, 6, 7, 8, 11, 12, 13, 14, 16, 17, 18];

export const SimulatorExportPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [result] = SimulatorEquipmentForCharacter.use({ workspaceId, characterId });
    const now = useNow();
    const [withTargets, setWithTargets] = useState(false);
    const text = useTranslation(simulatorExportText);
    const { slots } = useTranslation(gearTargetText);
    const format = useMessageFormat();
    const evidence = result.data[0];
    const loadout = withTargets && evidence?.withTargets ? evidence.withTargets : evidence?.equipped;
    const slotNames = (ids: number[]) => ids.map(id => id === 0 ? text.ammo : slots[id as keyof typeof slots] ?? String(id)).join(', ');
    const bySlot = new Map(loadout?.items.map(row => [row.slot, row]));
    const items = simulatorSlots.flatMap(slot => {
        const row = bySlot.get(slot);
        return row ? [{ id: row.itemId, enchant: row.enchantId ?? undefined }] : [];
    });
    const simText = items.length ? JSON.stringify({ player: { equipment: { items } } }, null, 2) : '';
    const ids = loadout?.items.map(row => row.itemId).join('\n') ?? '';

    return <Panel title={text.title}>
        <QueryState {...result} isEmpty={!evidence} emptyMessage={text.empty}>
            {evidence && loadout && <Stack spacing={1} className='atlas-no-print'>
                <DemoChip isDemo={evidence.isDemo} />
                <Typography variant='body2'>{text.intro}</Typography>
                <Typography variant='body2' color='text.secondary'>{evidence.observedAt
                    ? format.fill(text.observed, { age: formatRelative(evidence.observedAt, now, format.locale) }) : text.unknownAge}</Typography>
                {evidence.withTargets && <FormControlLabel label={text.withTargets}
                    control={<Checkbox checked={withTargets} onChange={event => setWithTargets(event.target.checked)} />} />}
                {withTargets && evidence.withTargets && <Typography variant='body2'>{text.targetNote}</Typography>}
                {loadout.missingSlots.length > 0 && <Typography variant='body2'>{format.fill(text.missing, { slots: slotNames(loadout.missingSlots) })}</Typography>}
                {loadout.conflictingTargets.length > 0 && <Typography variant='body2'>{format.fill(text.conflicts, { slots: slotNames(loadout.conflictingTargets) })}</Typography>}
                <Typography variant='body2' color='text.secondary'>{text.details}</Typography>
                {!ids && <Typography role='status'>{text.noItems}</Typography>}
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                    <Stack role='group' aria-label={text.wowsims}><Typography component='h3' variant='subtitle2'>{text.wowsims}</Typography><PrintActions audience={ExportAudience.Shareable} key={simText} text={simText} print={false} /></Stack>
                    <Stack role='group' aria-label={text.ids}><Typography component='h3' variant='subtitle2'>{text.ids}</Typography><PrintActions audience={ExportAudience.Shareable} key={ids} text={ids} print={false} /></Stack>
                </Stack>
            </Stack>}
        </QueryState>
    </Panel>;
};
