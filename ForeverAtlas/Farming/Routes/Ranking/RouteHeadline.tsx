// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { followAnchor } from '../../../Design/followAnchor';
import { HeadlineCard } from '../../../Design/HeadlineCard';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useAdviceNoteAsWritten } from '../../../Today/Advice/useAdviceNote';
import { farmingText } from '../../farmingText';
import { formatRate } from '../../money';
import type { CharacterOption } from '../../useCharacterNames';
import { RouteHeadlineForCharacter } from './CharacterRanking';
import { RankingForWorkspace, type FarmRouteRanking } from './Ranking';
import { chooseRouteHeadline, routeAlternatives, routeBasis } from './routeHeadline';
import { formatRoutePace } from './routePace';
import '../../../Today/Advice/Current/ActivityViews.css';

type WorkspaceHeadlineProps = { workspaceId: string; isDemo: boolean };

type RouteHeadlineProps = WorkspaceHeadlineProps & {
    characters: readonly CharacterOption[];
    character?: CharacterOption;
    onSelectCharacter: (id: string) => void;
};

/** The best route first: its gold per hour in large type and what it rests on. */
export const RouteHeadline = ({ workspaceId, isDemo, characters, character, onSelectCharacter }: RouteHeadlineProps) => {
    const [chosen, setChosen] = useState<string>();
    const { routes: { headline: text } } = useTranslation(farmingText);

    return (
        <>
            {characters.length > 0 && <LabeledDropdown label={text.character} value={character?.id ?? ''} width='180px' onChange={onSelectCharacter}
                options={[{ value: '', label: text.allCharacters }, ...characters.map(option => ({ value: option.id, label: option.name }))]} />}
            {character
                ? <CharacterRouteHeadline key={character.id} workspaceId={workspaceId} isDemo={isDemo} characterId={character.id} />
                : <WorkspaceRouteHeadline workspaceId={workspaceId} isDemo={isDemo} chosen={chosen} onChoose={setChosen} />}
        </>
    );
};

const WorkspaceRouteHeadline = ({ workspaceId, isDemo, chosen, onChoose }: WorkspaceHeadlineProps & {
    chosen?: string;
    onChoose: (key: string) => void;
}) => {
    const [result] = RankingForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const { routes: { headline: text } } = useTranslation(farmingText);
    if (!result.isSuccess) return null;

    const headline = chooseRouteHeadline(result.data, chosen);
    if (!headline) {
        return (
            <Surface as='section' className='activity-views__hero' aria-label={text.ariaLabel}>
                <p className='activity-views__text'>{text.emptyMessage}</p>
                <Button variant='solid' size='small' label={text.emptyAction}
                    onClick={() => followAnchor('log-session-title')} />
            </Surface>
        );
    }

    return <RankedRouteHeadline route={headline} isDemo={isDemo} label={text.label} ariaLabel={text.ariaLabel}
        alternatives={routeAlternatives(result.data, headline.routeId.toString())} onChoose={onChoose} />;
};

const CharacterRouteHeadline = ({ workspaceId, isDemo, characterId }: WorkspaceHeadlineProps & { characterId: string }) => {
    const [result] = RouteHeadlineForCharacter.use({ workspaceId: Guid.parse(workspaceId), characterId: Guid.parse(characterId) });
    const { routes: { headline: text } } = useTranslation(farmingText);
    const { bestRoute, bestThroughLevel, observedLevel } = result.data ?? {};

    return (
        <QueryState {...result} hasData={result.hasData}>
            {bestRoute ? (
                <RankedRouteHeadline route={bestRoute} isDemo={isDemo} label={text.bestForCharacter} ariaLabel={text.bestForCharacter}>
                    <p className='activity-views__basis'>{bestThroughLevel == null
                        ? text.bestAtEveryLevel
                        : fillTemplate(text.bestThroughLevel, { level: bestThroughLevel })}</p>
                    <p className='activity-views__basis'>{text.levelRule}</p>
                </RankedRouteHeadline>
            ) : (
                <Surface as='section' className='activity-views__hero' aria-label={text.bestForCharacter}>
                    <p className='activity-views__text'>{observedLevel == null ? text.levelNotObserved : text.noEligibleRoutes}</p>
                    <p className='activity-views__basis'>{text.levelRule}</p>
                </Surface>
            )}
        </QueryState>
    );
};

const RankedRouteHeadline = ({ route, isDemo, label, ariaLabel, alternatives = [], onChoose, children }: {
    route: FarmRouteRanking;
    isDemo: boolean;
    label: string;
    ariaLabel: string;
    alternatives?: readonly FarmRouteRanking[];
    onChoose?: (key: string) => void;
    children?: ReactNode;
}) => {
    const messages = useTranslation(farmingText);
    const { common, routes: { headline: text } } = messages;
    const locale = useLocale()?.formatLocale;
    const basis = routeBasis(route, isDemo);
    const note = useAdviceNoteAsWritten();
    return (
        <HeadlineCard
            ariaLabel={ariaLabel}
            label={label}
            title={route.name}
            value={formatRate(route.estimateCopperPerHour, common.unknown, locale)}
            valueTitle={text.valueTitle}
            basis={basis.kind === 'example' ? text.basisExample
                : basis.kind === 'sessions' ? fillTemplate(text.basisSessions, { count: basis.count })
                    : text.basisBenchmark}
            statedDefaults={route.statedDefaults?.map(note)}
            alternativesLabel={text.alternatives}
            alternatives={alternatives.map(alternative => ({
                key: alternative.routeId.toString(),
                title: alternative.name,
                value: formatRate(alternative.estimateCopperPerHour, common.unknown, locale),
                ariaLabel: fillTemplate(text.makeHeadline, { title: alternative.name }),
            }))}
            onChoose={onChoose}>
            <p className='activity-views__basis'>{formatRoutePace(route.paceRange, messages, locale)}</p>
            {children}
        </HeadlineCard>
    );
};
