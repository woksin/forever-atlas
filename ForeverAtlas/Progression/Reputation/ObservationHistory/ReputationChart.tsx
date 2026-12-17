// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { QueryState } from '../../../Design/QueryState';
import { StepLineChart } from '../../../Design/StepLineChart';
import { recentStepSamples } from '../../../Design/stepLinePath';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { progressChartText } from '../../Charts/progressChartText';
import { label, Panel, useProgressionLabels } from '../../progressionShared';
import { ReputationTrendsForCharacter } from './ReputationTrend';

export const ReputationChart = ({ workspaceId, characterId, names }: {
    workspaceId: Guid; characterId: Guid; names: ReadonlyMap<number, string>;
}) => {
    const [result] = ReputationTrendsForCharacter.use({ workspaceId, characterId });
    const [selected, setSelected] = useState<number>();
    const text = useTranslation(progressChartText);
    const labels = useProgressionLabels();
    const { fill, locale } = useMessageFormat();
    const timestamps = new Set(recentStepSamples(result.data.map(({ at }) => ({ at: at.getTime(), value: null }))).map(({ at }) => at));
    const snapshots = result.data.filter(({ at }) => timestamps.has(at.getTime()));
    const options = [...new Set(snapshots.flatMap(snapshot => snapshot.ranks.map(rank => rank.factionId)))]
        .map(id => ({ value: id, label: names.get(id) ?? fill(text.factionNumber, { id }) }))
        .sort((a, b) => a.label.localeCompare(b.label, locale));
    const faction = options.find(option => option.value === selected) ?? options[0];
    const samples = faction ? snapshots.map(snapshot => ({
        at: snapshot.at.getTime(), value: snapshot.ranks.find(rank => rank.factionId === faction.value)?.standing,
    })) : [];

    return (
        <Panel title={text.reputationTitle}>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData}
                isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={false}>
                {faction && <LabeledDropdown label={text.faction} value={faction.value} options={options} onChange={setSelected} />}
                <StepLineChart label={faction ? `${text.reputationTitle}: ${faction.label}` : text.reputationTitle}
                    valueLabel={text.standing} samples={samples} formatValue={standing => label(labels.standings, standing, '')} />
            </QueryState>
        </Panel>
    );
};
