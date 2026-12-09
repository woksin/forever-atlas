// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, TextInput } from '@cratis/components/Common';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { PlannedTalent, TalentBuild } from './planTypes';
import { sameTalent, talentKey } from './talentPlanComparison';
import { useTalentLabel } from './TalentPlanDiff';
import { talentPlansText } from './talentPlansText';
import './talents.css';

export const TalentBuildEditor = ({ build, observed, busy, onSave }: {
    build?: TalentBuild;
    observed: PlannedTalent[];
    busy: boolean;
    onSave: (name: string, ranks: PlannedTalent[]) => void;
}) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const label = useTalentLabel();
    const ids = useId();
    const [name, setName] = useState(build?.name ?? '');
    const [ranks, setRanks] = useState<Record<string, string>>({});
    const [removed, setRemoved] = useState<ReadonlySet<string>>(new Set());
    const editable = observed.filter(row => !build?.talents.some(prior => talentKey(prior) === talentKey(row) && !sameTalent(prior, row)));
    const retained = (build?.talents ?? []).filter(row => !editable.some(latest => sameTalent(row, latest)));
    const before = new Map(build?.talents.map(row => [talentKey(row), row.rank]));
    const input = (row: PlannedTalent) => ranks[talentKey(row)] ?? String(build ? before.get(talentKey(row)) ?? 0 : row.rank);
    const valid = (row: PlannedTalent) => /^\d{1,2}$/.test(input(row)) && Number(input(row)) <= row.maxRank;
    const canSave = (Boolean(build) || (Boolean(name.trim()) && observed.length > 0)) && editable.every(valid);
    const save = () => onSave(name.trim(), [
        ...editable.map(row => ({ ...row, rank: Number(input(row)) })).filter(row => row.rank > 0),
        ...retained.filter(row => !removed.has(talentKey(row))),
    ]);

    return <form className='talents__grid' onSubmit={event => { event.preventDefault(); if (canSave && !busy) save(); }}>
        {!build && <div className='talents__field'>
            <label htmlFor={`${ids}-name`}>{text.name}</label>
            <TextInput id={`${ids}-name`} required value={name} maxLength={80} onChange={setName} />
        </div>}
        {editable.length === 0 && <p className='talents__text'>{text.noRows}</p>}
        <div className='talents__fields'>
            {editable.map(row => <div key={talentKey(row)} className='talents__field'>
                <label htmlFor={`${ids}-${talentKey(row)}`}>{label(row)}</label>
                <input id={`${ids}-${talentKey(row)}`} className='talents__number' type='number' min={0} max={row.maxRank} step={1}
                    value={input(row)} aria-invalid={!valid(row)} aria-describedby={`${ids}-${talentKey(row)}-hint`}
                    onChange={event => setRanks({ ...ranks, [talentKey(row)]: event.target.value })} />
                <span id={`${ids}-${talentKey(row)}-hint`} className='talents__caption'>{format.fill(text.rankRange, { max: row.maxRank })}</span>
            </div>)}
        </div>
        {retained.map(row => <div key={talentKey(row)}>
            <p className='talents__text'>{format.fill(text.retained, { talent: label(row), rank: row.rank })}</p>
            <Checkbox label={format.fill(text.removeRank, { talent: label(row) })} checked={removed.has(talentKey(row))} onChange={checked => {
                const next = new Set(removed);
                if (checked) next.add(talentKey(row));
                else next.delete(talentKey(row));
                setRemoved(next);
            }} />
        </div>)}
        <div><Button type='submit' disabled={!canSave || busy} label={text.save} /></div>
    </form>;
};
