// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { Freshness, freshnessOf } from '../../Characters/Hub/freshness';

/** The addon sections Atlas observes per character, in matrix column order. */
export type CoverageSectionId =
    | 'bags' | 'bank' | 'mail' | 'auctions' | 'auctionMail' | 'equipment' | 'professions' | 'lockouts'
    | 'quests' | 'questHistory' | 'talents' | 'reputation' | 'currency' | 'clientBuild' | 'mounts'
    | 'legacyPoints' | 'wellRested' | 'legacyChallenges' | 'libraryBooks';

export interface CoverageSection {
    id: CoverageSectionId;
    /** Where Atlas does not expose the section's observation time or completeness, so it cannot be judged. */
    exposed: boolean;
}

/** Section labels and the in-game action in the addon README's wording live in `settingsText`. */
export const coverageSections: readonly CoverageSection[] = [
    { id: 'bags', exposed: true },
    { id: 'bank', exposed: true },
    { id: 'mail', exposed: true },
    { id: 'auctions', exposed: true },
    { id: 'auctionMail', exposed: false },
    { id: 'equipment', exposed: true },
    { id: 'professions', exposed: true },
    { id: 'lockouts', exposed: true },
    { id: 'quests', exposed: true },
    { id: 'questHistory', exposed: true },
    { id: 'talents', exposed: true },
    { id: 'reputation', exposed: true },
    { id: 'currency', exposed: true },
    { id: 'clientBuild', exposed: true },
    { id: 'mounts', exposed: true },
    { id: 'legacyPoints', exposed: true },
    { id: 'wellRested', exposed: true },
    { id: 'legacyChallenges', exposed: true },
    { id: 'libraryBooks', exposed: true },
];

export interface CoverageCell {
    id: CoverageSectionId;
    completeness?: SectionCompleteness;
    observedAt?: Date | string;
    /** Seven day rule from the character hub; `undefined` when Atlas does not expose the section. */
    freshness?: Freshness;
    source?: string;
}

export const cellOf = (
    id: CoverageSectionId,
    section: { completeness?: SectionCompleteness | null; observedAt?: Date | string | null; source?: string | null } | undefined | null,
    source?: string,
    now?: Date
): CoverageCell => ({
    id,
    completeness: section?.completeness ?? undefined,
    observedAt: section?.observedAt ?? undefined,
    freshness: freshnessOf(section?.observedAt, section?.completeness ?? undefined, now),
    // A per-container source recorded with the observation wins; otherwise the latest batch's source is shown for dated sections.
    source: section?.source ?? (section?.observedAt ? source : undefined),
});

/** A gap is anything not fresh and complete; partial data is a lower bound and stale data is a snapshot. */
export const isGap = (cell: CoverageCell): boolean =>
    cell.freshness !== undefined && (cell.freshness !== 'fresh' || cell.completeness !== SectionCompleteness.complete);

export interface CoverageSummary { fresh: number; total: number; characters: number }

export const summarize = (cellsByCharacter: Record<string, CoverageCell[]>): CoverageSummary => {
    const lists = Object.values(cellsByCharacter);
    const cells = lists.flat().filter(cell => cell.freshness !== undefined);
    return { fresh: cells.filter(cell => cell.freshness === 'fresh').length, total: cells.length, characters: lists.length };
};
