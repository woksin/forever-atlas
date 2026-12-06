// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { MenuItem, Paper, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { panelPadding } from '../../Design/responsive';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GoldHistoriesInWorkspace } from './GoldHistory';
import type { GoldBalanceHistory } from './GoldHistory';
import { GoldHistoryChart } from './GoldHistoryChart';
import { goldHistoryText } from './goldHistoryText';

interface GoldHistoryPanelProps {
    workspaceId: string;
    characterId?: string;
    ruleset?: string;
}

export const GoldHistoryPanel = ({ workspaceId, characterId, ruleset }: GoldHistoryPanelProps) => {
    const text = useTranslation(goldHistoryText);
    const format = useMessageFormat();
    const titleId = useId();
    const [choice, setChoice] = useState('');
    const [result] = GoldHistoriesInWorkspace.use({
        workspaceId: Guid.parse(workspaceId), characterId: characterId ? Guid.parse(characterId) : undefined, ruleset,
    });
    const labelOf = (history: GoldBalanceHistory) => {
        const label = history.isAccount ? format.fill(text.account, { name: history.name, region: history.region, ruleset: history.ruleset }) : history.name;
        return history.isDemo ? format.fill(text.sample, { name: label }) : label;
    };
    const histories = (result.data ?? []).filter(history => history.workspaceId?.toString() === workspaceId &&
        (!characterId || (!history.isAccount && history.id?.toString() === characterId)) &&
        (!ruleset || history.ruleset.toLowerCase() === ruleset.toLowerCase()));
    const options = histories.map(history => ({ history, id: history.id.toString(), label: labelOf(history) }))
        .sort((a, b) => Number(b.history.isAccount) - Number(a.history.isAccount) || a.label.localeCompare(b.label, format.locale));
    const selected = options.find(option => option.id === choice) ?? options[0];

    return (
        <Paper component='section' variant='outlined' aria-labelledby={titleId} sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
            <Typography id={titleId} variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <QueryState {...result} isEmpty={!selected} emptyMessage={text.empty}>
                {selected && (
                    <>
                        {!characterId && <TextField select size='small' label={text.scope} value={selected.id} onChange={event => setChoice(event.target.value)}>
                            {options.map(option => <MenuItem key={option.id} value={option.id} sx={{ whiteSpace: 'normal', overflowWrap: 'anywhere' }}>{option.label}</MenuItem>)}
                        </TextField>}
                        {selected.history.isAccount && <Typography variant='body2' color='text.secondary'>{text.accountNote}</Typography>}
                        <GoldHistoryChart key={selected.id} history={selected.history} label={selected.label} />
                    </>
                )}
            </QueryState>
        </Paper>
    );
};
