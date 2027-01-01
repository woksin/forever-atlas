// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { FoldedSection } from '../../Design/FoldedSection';
import { QueryState } from '../../Design/QueryState';
import { StepLineChart } from '../../Design/StepLineChart';
import { recentStepSamples } from '../../Design/stepLinePath';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { progressChartText } from '../../Progression/Charts/progressChartText';
import type { MatrixCharacter } from '../Matrix/Overview/Overview';
import { professionsText } from '../professionsText';
import type { SkillPace } from './SkillPace';

export const paceByCharacter = (pace: QueryResultWithState<SkillPace[]>) =>
    pace.isReady && pace.hasData ? new Map(pace.data.map(row => [row.characterId.toString(), row])) : undefined;

export const ProfessionSkillChart = ({ character, pace, readings }: {
    character: MatrixCharacter | undefined;
    pace: QueryResultWithState<SkillPace[]>;
    readings: ReadonlyMap<string, SkillPace> | undefined;
}) => {
    const text = useTranslation(progressChartText);
    const [choice, setChoice] = useState<boolean>();
    if (!character) return null;
    return (
        <FoldedSection title={text.professionTitle} level='h2' choice={choice} onChoose={setChoice}>
            <QueryState isReady={pace.isReady} isPerforming={pace.isPerforming} hasData={pace.hasData}
                isAuthorized={pace.isAuthorized} isSuccess={pace.isSuccess} isEmpty={false}>
                <SkillSeries key={character.characterId.toString()} name={character.characterName}
                    character={readings?.get(character.characterId.toString())} />
            </QueryState>
        </FoldedSection>
    );
};

const SkillSeries = ({ character, name }: { character?: SkillPace; name: string }) => {
    const [selected, setSelected] = useState<string>();
    const text = useTranslation(progressChartText);
    const { pace } = useTranslation(professionsText);
    const { locale } = useMessageFormat();
    const series = (character?.professions ?? []).map(profession => ({
        key: profession.professionKey,
        samples: recentStepSamples(profession.readings.map(({ at, value }) => ({ at: at.getTime(), value }))),
    })).filter(series => series.samples.some(sample => sample.value != null)).sort((a, b) => a.key.localeCompare(b.key, locale));
    const profession = series.find(option => option.key === selected) ?? series[0];
    return (
        <>
            <p className='professions-text'>{name}</p>
            {character?.hasMixedSources && <p className='professions-text professions-text--secondary'>{pace.mixedSources}</p>}
            {profession && <LabeledDropdown label={text.profession} value={profession.key}
                options={series.map(option => ({ value: option.key, label: option.key }))} onChange={setSelected} />}
            <StepLineChart label={profession ? `${text.professionTitle}: ${name}, ${profession.key}` : text.professionTitle}
                valueLabel={text.skill} samples={profession?.samples ?? []} />
        </>
    );
};
