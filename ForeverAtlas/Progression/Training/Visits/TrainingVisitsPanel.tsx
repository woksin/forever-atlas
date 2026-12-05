// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Stack, TextField, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { TrainingVisitPlanForCharacter, type TrainingBill } from './Visits';
import { trainerVisitText } from './trainerVisitText';

export const TrainingBillLine = ({ bill, missing }: { bill: TrainingBill; missing?: number }) => {
    const text = useTranslation(trainerVisitText);
    const { fill, locale } = useMessageFormat();
    const price = (copper?: number | null) => copper == null ? text.unknown : formatCopper(copper, locale);
    return <Stack spacing={0.5}>
        <Typography variant='body2'>{fill(text.bill, { level: bill.targetLevel, low: price(bill.lowCopper), high: price(bill.highCopper) })}</Typography>
        <Typography variant='caption' color='text.secondary'>{bill.lastVisitAt
            ? fill(text.last, { age: formatRelative(bill.lastVisitAt, undefined, locale) }) : text.noVisit}</Typography>
        <Typography variant='caption' color='text.secondary'>{missing == null ? text.missingUnknown : fill(text.missing, { count: missing })}</Typography>
        <Typography variant='caption' color='text.secondary'>{text.retained}</Typography>
    </Stack>;
};

type PlanProps = { workspaceId: Guid; characterId: Guid; targetLevel: number; expected: string };

const Plan = ({ workspaceId, characterId, targetLevel, expected }: PlanProps) => {
    const text = useTranslation(trainerVisitText);
    const { fill, locale } = useMessageFormat();
    const [result] = TrainingVisitPlanForCharacter.use({ workspaceId, characterId, targetLevel });
    const row = result.data.find(entry => entry.bill.targetLevel === targetLevel);
    const visits = row?.visits ?? [];
    const trainerKey = (name: string) => name.trim().toLowerCase();
    const entered = new Set(expected.split(';').map(trainerKey).filter(Boolean));
    const visited = new Set(visits.map(visit => trainerKey(visit.trainer)));
    const missing = [...entered].filter(name => !visited.has(name)).length;
    return <QueryState {...result} hasData={!!row} isEmpty={!row}>
        {row && <TrainingBillLine bill={row.bill} missing={entered.size > 0 ? missing : undefined} />}
        {visits.map(visit => <Typography key={visit.trainer} variant='caption' color='text.secondary'>
            {fill(text.visit, { trainer: visit.trainer, age: formatRelative(visit.at, undefined, locale), count: visit.services.length })}
        </Typography>)}
    </QueryState>;
};

type PanelProps = { workspaceId: Guid; characterId: Guid; level?: number | null; isDemo: boolean };

export const TrainingVisitsPanel = ({ workspaceId, characterId, level, isDemo }: PanelProps) => {
    const text = useTranslation(trainerVisitText);
    const [target, setTarget] = useState<string>();
    const [expected, setExpected] = useState('');
    const targetLevel = target === undefined ? (level == null ? undefined : Math.min(255, level + 1)) : Number(target);
    const valid = targetLevel != null && Number.isInteger(targetLevel) && targetLevel >= 1 && targetLevel <= 255;
    return <Panel title={text.title}>
        <Stack spacing={1.5}>
            {isDemo && <Typography variant='caption'>{text.synthetic}</Typography>}
            <TextField fullWidth label={text.target} size='small' type='number' value={target ?? targetLevel ?? ''}
                error={target !== undefined && !valid} helperText={!valid ? text.invalidTarget : undefined}
                onChange={event => setTarget(event.target.value)} />
            <TextField fullWidth label={text.expected} size='small' value={expected} onChange={event => setExpected(event.target.value)} />
            {valid && <Plan workspaceId={workspaceId} characterId={characterId} targetLevel={targetLevel} expected={expected} />}
            <Typography variant='caption' color='text.secondary'>{text.method}</Typography>
        </Stack>
    </Panel>;
};
