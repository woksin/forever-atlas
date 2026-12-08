// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { NumberInput, TextInput } from '@cratis/components/Common';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { TrainingVisitPlanForCharacter, type TrainingBill } from './Visits';
import { trainerVisitText } from './trainerVisitText';
import '../Training.css';

export const TrainingBillLine = ({ bill, missing }: { bill: TrainingBill; missing?: number }) => {
    const text = useTranslation(trainerVisitText);
    const { fill, locale } = useMessageFormat();
    const price = (copper?: number | null) => copper == null ? text.unknown : formatCopper(copper, locale);
    return <div className='training-stack training-stack--tight'>
        <p className='training-body'>{fill(text.bill, { level: bill.targetLevel, low: price(bill.lowCopper), high: price(bill.highCopper) })}</p>
        <span className='training-caption training-muted'>{bill.lastVisitAt
            ? fill(text.last, { age: formatRelative(bill.lastVisitAt, undefined, locale) }) : text.noVisit}</span>
        <span className='training-caption training-muted'>{missing == null ? text.missingUnknown : fill(text.missing, { count: missing })}</span>
        <span className='training-caption training-muted'>{text.retained}</span>
    </div>;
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
        {visits.map(visit => <span key={visit.trainer} className='training-caption training-muted'>
            {fill(text.visit, { trainer: visit.trainer, age: formatRelative(visit.at, undefined, locale), count: visit.services.length })}
        </span>)}
    </QueryState>;
};

type PanelProps = { workspaceId: Guid; characterId: Guid; level?: number | null; isDemo: boolean };

export const TrainingVisitsPanel = ({ workspaceId, characterId, level, isDemo }: PanelProps) => {
    const text = useTranslation(trainerVisitText);
    const [target, setTarget] = useState<number | null>();
    const [expected, setExpected] = useState('');
    const expectedId = useId();
    const targetId = useId();
    const targetLevel = target === undefined ? (level == null ? undefined : Math.min(255, level + 1)) : target ?? undefined;
    const valid = targetLevel != null && Number.isInteger(targetLevel) && targetLevel >= 1 && targetLevel <= 255;
    return <Panel title={text.title}>
        <div className='training-stack training-stack--cozy'>
            {isDemo && <span className='training-caption'>{text.synthetic}</span>}
            <div className='training-field'>
                <label htmlFor={targetId}>{text.target}</label>
                <NumberInput id={targetId} value={target === undefined ? targetLevel ?? null : target} onChange={setTarget} maximumFractionDigits={20} useGrouping={false}
                    invalid={target !== undefined && !valid} errorMessage={text.invalidTarget} />
            </div>
            <div className='training-field'>
                <label htmlFor={expectedId}>{text.expected}</label>
                <TextInput id={expectedId} value={expected} onChange={setExpected} />
            </div>
            {valid && <Plan workspaceId={workspaceId} characterId={characterId} targetLevel={targetLevel} expected={expected} />}
            <span className='training-caption training-muted'>{text.method}</span>
        </div>
    </Panel>;
};
