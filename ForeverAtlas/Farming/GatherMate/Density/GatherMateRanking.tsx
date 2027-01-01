// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Checkbox } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { FoldedSection } from '../../../Design/FoldedSection';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { MatrixForWorkspace, type MatrixCharacter } from '../../../Professions/Matrix/Overview/Overview';
import { formatInstant } from '../../money';
import { GatherMateDensityForWorkspace, type GatherMateZone } from './Density';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { FarmingTable } from '../../FarmingTable';
import { GatherMateRankingViewModel } from './GatherMateRankingViewModel';
import './GatherMateRanking.css';

const RankedZonesTable = ({ rows }: { rows: ReturnType<GatherMateRankingViewModel['rank']>['rows'] }) => {
    const { gatherRanking: ranking } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return rows.length === 0
    ? <p className='gather-ranking__text gather-ranking__text--secondary'>{ranking.noMatches}</p>
    : <FarmingTable label={ranking.tableLabel}>
            <thead><tr><th scope='col'>{ranking.rank}</th><th scope='col'>{ranking.zone}</th><th scope='col' className='farming-table__number'>{ranking.rankedNodes}</th><th scope='col'>{ranking.nodeTypes}</th></tr></thead>
            <tbody>
                {rows.map(({ zone, types, count }, index) => <tr key={zone.mapId}>
                    <th scope='row'>{index + 1}</th>
                    <td>{fillTemplate(ranking.map, { id: zone.mapId })}</td>
                    <td className='farming-table__number'>{count.toLocaleString(locale)}{count !== zone.count && ` / ${zone.count.toLocaleString(locale)}`}</td>
                    <td>{types.map(type => fillTemplate(ranking.nodeType, { category: type.category, id: type.nodeTypeId, count: type.count.toLocaleString(locale) })).join(' · ')}</td>
                </tr>)}
            </tbody>
        </FarmingTable>;
};

const ZoneRanking = withViewModel(GatherMateRankingViewModel, (
    { props: { zones, workspaceId }, viewModel }: IViewContext<GatherMateRankingViewModel, { zones: readonly GatherMateZone[]; workspaceId: Guid }>,
) => {
    const [matrix, refresh] = MatrixForWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const { gatherRanking: ranking } = useTranslation(farmingText);
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const matrixCharacters: readonly MatrixCharacter[] = matrix.isSuccess && matrix.isReady && matrix.hasData ? matrix.data.characters : [];
    const { characters, canFilter, rows } = viewModel.rank(zones, matrixCharacters);

    return (
        <>
            <QueryState isReady={matrix.isReady} isPerforming={matrix.isPerforming} hasData={matrix.hasData} isAuthorized={matrix.isAuthorized} isSuccess={matrix.isSuccess}>
                {characters.length > 0
                    ? <ul className='gather-ranking__list'>
                        {characters.map(character => <li key={character.id}>
                            {character.name}: {character.professions.map(profession => profession.name).join(', ')}
                        </li>)}
                    </ul>
                    : <p className='gather-ranking__text gather-ranking__text--secondary'>{ranking.noProfessions}</p>}
            </QueryState>
            {canFilter
                ? <Checkbox label={ranking.includeAll} checked={viewModel.showAll} onChange={checked => viewModel.setShowAll(checked)} />
                : <p className='gather-ranking__text gather-ranking__text--secondary'>{ranking.showingAll}</p>}
            <RankedZonesTable rows={rows} />
        </>
    );
});

export const GatherMateRanking = ({ workspaceId }: { workspaceId: string }) => {
    const id = Guid.parse(workspaceId);
    const [result] = GatherMateDensityForWorkspace.use({ workspaceId: id });
    const snapshot = result.data[0]?.snapshot;
    const [choice, setChoice] = useState<boolean>();
    const problem = !result.isAuthorized || (result.isReady && !result.isPerforming && !result.isSuccess);
    const { gatherRanking: ranking } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;

    return (
        <FoldedSection title={ranking.title} level='h2' choice={choice} onChoose={setChoice} sign={problem ? 'problem' : undefined}>
            <p className='gather-ranking__text gather-ranking__text--secondary'>
                {ranking.intro}
            </p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!snapshot} emptyMessage={ranking.empty}>
                {snapshot && <>
                    <p className='gather-ranking__caption'>{fillTemplate(ranking.snapshot, { when: formatInstant(snapshot.importedAt, undefined, locale) })}</p>
                    <ZoneRanking zones={snapshot.zones} workspaceId={id} />
                </>}
            </QueryState>
        </FoldedSection>
    );
};
