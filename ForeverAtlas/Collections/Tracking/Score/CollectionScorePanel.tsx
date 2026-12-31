// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, NumberInput } from '@cratis/components/Common';
import { HeadlineCard } from '../../../Design/HeadlineCard';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection } from '../../../Design/FoldedSection';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import { CollectionScoreInWorkspace, type CategoryScore } from './Score';
import { collectionScoreText } from './collectionScoreText';
import {
    defaultScoreChoices, maxWeight, readScoreChoices, scoreKinds, toWeightsArgument, writeScoreChoices, type ScoreChoices, type ScoreKind,
} from './collectionScorePreferences';
import '../../../Agenda/agenda.css';
import './CollectionScorePanel.css';

const WeightRow = ({ kind, choice, onChange }: {
    kind: ScoreKind; choice: ScoreChoices[ScoreKind]; onChange: (choice: ScoreChoices[ScoreKind]) => void;
}) => {
    const text = useTranslation(collectionScoreText);
    const { format } = useMarketFormat();
    const id = useId();
    const name = text.kinds[kind];
    return <li className='collection-score__row agenda-inline'>
        <Checkbox label={format.fill(text.track, { kind: name })} checked={choice.tracked} onChange={tracked => onChange({ ...choice, tracked })} />
        <label htmlFor={id}>{format.fill(text.weight, { kind: name })}</label>
        <NumberInput id={id} className='collection-score__weight' value={choice.weight} min={1} max={maxWeight} useGrouping={false} maximumFractionDigits={0} disabled={!choice.tracked}
            onChange={next => { if (next !== null && Number.isInteger(next) && next >= 1 && next <= maxWeight) onChange({ ...choice, weight: next }); }} />
    </li>;
};

/** The player's own weighted collection score. The percentage and each contribution come from the server. */
export const CollectionScorePanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(collectionScoreText);
    const { format } = useMarketFormat();
    const key = workspaceId.toString();
    const [choices, setChoices] = useState(() => readScoreChoices(key));
    const [weightsOpen, chooseWeights] = useState<boolean>();
    const [result] = CollectionScoreInWorkspace.use({ workspaceId, weights: toWeightsArgument(choices) });
    const update = (next: ScoreChoices) => { setChoices(next); writeScoreChoices(key, next); };
    const score = result.data?.[0];
    const counted = score?.categories.filter(category => category.state === 'counted') ?? [];
    const percent = (value: number | undefined | null) => (value ?? 0).toLocaleString(format.locale, { minimumFractionDigits: 1, maximumFractionDigits: 1 });
    const line = (category: CategoryScore) => {
        const kind = text.kinds[category.kind as ScoreKind];
        return category.state === 'counted'
            ? format.fill(text.detail, {
                kind, collected: format.number(category.collected ?? 0), total: format.number(category.total ?? 0),
                percent: percent(category.percent), weight: category.weight, contribution: percent(category.contribution),
            })
            : format.fill(category.state === 'notTracked' ? text.notTracked : text.notObserved, { kind });
    };

    return <section className='collection-score agenda-stack' aria-labelledby='collection-score-title'>
        <h2 id='collection-score-title' className='agenda-heading'>{text.title}</h2>
        <QueryState {...result} hasData={result.hasData}>
            {score && <HeadlineCard ariaLabel={text.ariaLabel} label={text.label}
                value={score.percent == null ? text.none : format.fill(text.value, { percent: percent(score.percent) })}
                basis={score.percent == null ? text.noneBasis
                    : format.fill(text.basis, { count: counted.length, weight: score.totalWeight })}>
                <ul role='list'>{score.categories.map(category => <li key={category.kind}>{line(category)}</li>)}</ul>
            </HeadlineCard>}
        </QueryState>
        <FoldedSection title={text.weights} level='h3' choice={weightsOpen} onChoose={chooseWeights}>
            <ul role='list' className='agenda-stack'>
                {scoreKinds.map(kind => <WeightRow key={kind} kind={kind} choice={choices[kind]} onChange={choice => update({ ...choices, [kind]: choice })} />)}
            </ul>
            <Button className='agenda-start' label={text.reset} onClick={() => update(defaultScoreChoices())} />
        </FoldedSection>
        <h3 className='agenda-heading agenda-heading--sub'>{text.past}</h3>
        <p className='agenda-text agenda-secondary'>{text.noEarlier}</p>
    </section>;
};
