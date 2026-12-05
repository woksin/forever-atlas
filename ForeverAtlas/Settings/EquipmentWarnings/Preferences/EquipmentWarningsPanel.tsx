// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Stack, TextField, Typography } from '@mui/material';
import { defaultRepairThreshold, parseEnchantSlots, parseRepairThreshold } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspaceSettingsText } from '../../workspaceSettingsText';
import { EquipmentWarningsInWorkspace, SetEquipmentWarnings } from './Preferences';

export const EquipmentWarningsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { equipment: text } = useTranslation(workspaceSettingsText);
    const format = useMessageFormat();
    const [query] = EquipmentWarningsInWorkspace.use({ workspaceId });
    const [command] = SetEquipmentWarnings.use();
    const runner = useCommandRunner();
    const stored = query.data[0];
    const [repair, setRepair] = useState(String(defaultRepairThreshold));
    const [slots, setSlots] = useState('');
    useEffect(() => {
        setRepair(String(stored?.repairThreshold ?? defaultRepairThreshold));
        setSlots(stored?.enchantSlots.join(', ') ?? '');
    }, [stored]);
    const threshold = parseRepairThreshold(repair);
    const enchants = parseEnchantSlots(slots);

    return <QueryState {...query} isEmpty={false}>
        <Stack component='form' spacing={1} sx={{ maxWidth: 520 }} onSubmit={event => {
            event.preventDefault();
            if (threshold === undefined || enchants === undefined || runner.busy) return;
            void runner.run(() => {
                command.workspaceId = workspaceId;
                command.repairThreshold = threshold;
                command.enchantSlots = enchants;
                command.onlyIfUnset = false;
                return command.execute();
            }, text.saveFailed);
        }}>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <TextField label={text.repair} value={repair} onChange={event => setRepair(event.target.value)} error={threshold === undefined}
                helperText={format.fill(text.repairHelp, { default: defaultRepairThreshold })} slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 3 } }} />
            <TextField label={text.enchants} value={slots} onChange={event => setSlots(event.target.value)} error={enchants === undefined}
                helperText={text.enchantsHelp} slotProps={{ htmlInput: { maxLength: 128 } }} />
            <Box><Button type='submit' variant='outlined' disabled={runner.busy || threshold === undefined || enchants === undefined}>{text.save}</Button></Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    </QueryState>;
};
