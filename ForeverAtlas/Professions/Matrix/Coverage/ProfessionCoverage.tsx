// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory';
import { CharacterRole } from '../../../Characters/Roster/Roles';
import { DemoChip, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { PlayedTimeInWorkspace } from '../../../Progression/Leveling/PlayedTime';
import { KnownRecipesInWorkspace } from '../../Recipes/Observing';
import { SecondarySkillsForWorkspace } from '../../Secondary/Overview';
import { MatrixForWorkspace } from '../Overview';
import { buildCoverage } from './buildCoverage';
import type { Coverage } from './Coverage';
import { CoverageSummary } from './CoverageSummary';
import { CoverageTable } from './CoverageTable';
import { coverageText } from './coverageText';
import { PlannedAltProfessions } from './PlannedAltProfessions';
import { readCoverage } from './readCoverage';

const useCoverageQueries = (workspaceId: Guid) => {
    const [matrix, refreshMatrix] = MatrixForWorkspace.use({ workspaceId });
    const [secondary, refreshSecondary] = SecondarySkillsForWorkspace.use({ workspaceId });
    const [played] = PlayedTimeInWorkspace.use({ workspaceId });
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const [recipes] = KnownRecipesInWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const recipeRevision = recipes.data.map(recipe => `${recipe.id}:${new Date(recipe.observedAt).getTime()}`).join('|');
    useRefreshOn(`${revision}|${recipeRevision}`, () => {
        refreshMatrix({ workspaceId });
        refreshSecondary({ workspaceId });
    });

    const sources = [matrix, secondary, played, roster, recipes];
    const isReady = sources.every(source => source.isReady);
    const isAuthorized = sources.every(source => source.isAuthorized);
    const hasFailure = sources.some(source => source.isReady && !source.isSuccess && !source.isPerforming);
    const hasData = [matrix, secondary, played].every(source => source.hasData);
    const isPerforming = !hasFailure && sources.some(source => source.isPerforming);
    const status = { isReady, isAuthorized, isSuccess: !hasFailure, hasData, isPerforming };
    if (![isReady, hasData, isAuthorized, status.isSuccess].every(Boolean)) return { status };
    const altIds = new Set(roster.data.filter(character => !character.roles?.includes(CharacterRole.main)).map(character => character.id.toString()));
    const input = readCoverage(matrix.data, secondary.data, recipes.data, { play: played.data.characters, altIds });
    return { status, isDemo: matrix.data.isDemo, input };
};

const CoverageContent = ({ workspaceId, coverage, now, isDemo }: { workspaceId: Guid; coverage: Coverage; now: Date; isDemo?: boolean }) => {
    const text = useTranslation(coverageText);
    return (
        <>
            <Panel title={text.title} aside={isDemo && <DemoChip />}>
                <p className='professions-text professions-text--secondary'>{text.coverageNote}</p>
                <CoverageTable workspaceId={workspaceId} coverage={coverage} now={now} />
            </Panel>
            <CoverageSummary coverage={coverage} now={now} />
        </>
    );
};

export const ProfessionCoverage = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(coverageText);
    const now = useNow();
    const { status, input, isDemo } = useCoverageQueries(workspaceId);
    const coverage = input && buildCoverage(input.columns, input.characters, now);
    const isEmpty = !status.hasData || coverage?.rows.length === 0;
    return (
        <>
            <PlannedAltProfessions workspaceId={workspaceId} />
            <QueryState {...status} isEmpty={isEmpty} emptyMessage={text.empty}>
                {coverage && <CoverageContent workspaceId={workspaceId} coverage={coverage} now={now} isDemo={isDemo} />}
            </QueryState>
        </>
    );
};
