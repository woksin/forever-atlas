// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface RankedRoute {
    routeId: { toString(): string };
    rank: number;
    measuredSessions: number;
    isSyntheticFixture: boolean;
}

/** How many ranked alternatives sit under the headline. */
export const routeAlternativeCount = 4;

/** The route the player chose among the alternatives, otherwise the top of the ranking. */
export const chooseRouteHeadline = <T extends RankedRoute>(routes: readonly T[], chosenId: string | undefined): T | undefined =>
    routes.find(route => route.routeId.toString() === chosenId)
    ?? routes.reduce<T | undefined>((best, route) => !best || route.rank < best.rank ? route : best, undefined);

/** The next ranked routes under the headline. */
export const routeAlternatives = <T extends RankedRoute>(routes: readonly T[], headlineId: string): T[] =>
    routes
        .filter(route => route.routeId.toString() !== headlineId)
        .sort((left, right) => left.rank - right.rank)
        .slice(0, routeAlternativeCount);

export type RouteBasis =
    | { kind: 'example' }
    | { kind: 'sessions'; count: number }
    | { kind: 'benchmark' };

/** What the route's rate rests on, from the counts the ranking already reports. */
export const routeBasis = (route: RankedRoute, isDemo: boolean): RouteBasis =>
    isDemo || route.isSyntheticFixture ? { kind: 'example' }
        : route.measuredSessions > 0 ? { kind: 'sessions', count: route.measuredSessions }
            : { kind: 'benchmark' };
