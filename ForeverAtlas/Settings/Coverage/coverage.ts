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
    label: string;
    /** Where Atlas does not expose the section's observation time or completeness, so it cannot be judged. */
    exposed: boolean;
    /** In-game action in the addon README's wording; `{name}` is the character. */
    action: string;
}

const login = 'Log in to {name} with the addon enabled';

export const coverageSections: readonly CoverageSection[] = [
    { id: 'bags', label: 'Bags', exposed: true, action: login },
    { id: 'bank', label: 'Bank', exposed: true, action: 'Open the personal bank on {name}' },
    { id: 'mail', label: 'Mail', exposed: true, action: 'Open the mailbox on {name}' },
    { id: 'auctions', label: 'Auctions', exposed: true, action: 'Open own auction listings on {name}' },
    { id: 'auctionMail', label: 'Auction mail', exposed: false, action: 'Open the mailbox on {name}' },
    { id: 'equipment', label: 'Equipment', exposed: true, action: login },
    { id: 'professions', label: 'Professions', exposed: true, action: 'Open your profession windows on {name}' },
    { id: 'lockouts', label: 'Lockouts', exposed: true, action: 'Open the raid information panel on {name}' },
    { id: 'quests', label: 'Quest log', exposed: true, action: login },
    { id: 'questHistory', label: 'Completed quests', exposed: true, action: login },
    { id: 'talents', label: 'Talents', exposed: true, action: login },
    { id: 'reputation', label: 'Reputation', exposed: true, action: login },
    { id: 'currency', label: 'Currency / gold', exposed: true, action: login },
    { id: 'clientBuild', label: 'Client build', exposed: true, action: login },
    { id: 'mounts', label: 'Mounts', exposed: true, action: login },
    { id: 'legacyPoints', label: 'Legacy points', exposed: true, action: login },
    { id: 'wellRested', label: 'Well Rested', exposed: true, action: login },
    { id: 'legacyChallenges', label: 'Legacy challenges', exposed: true, action: login },
    { id: 'libraryBooks', label: 'Library books', exposed: true, action: 'Turn in a library book quest on {name} with the addon enabled' },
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
    section: { completeness?: SectionCompleteness; observedAt?: Date | string | null; source?: string | null } | undefined | null,
    source?: string
): CoverageCell => ({
    id,
    completeness: section?.completeness,
    observedAt: section?.observedAt ?? undefined,
    freshness: freshnessOf(section?.observedAt, section?.completeness),
    // A per-container source recorded with the observation wins; otherwise the latest batch's source is shown for dated sections.
    source: section?.source ?? (section?.observedAt ? source : undefined),
});

/** A gap is anything not fresh and complete; partial data is a lower bound and stale data is a snapshot. */
export const isGap = (cell: CoverageCell): boolean =>
    cell.freshness !== undefined && (cell.freshness !== 'fresh' || cell.completeness !== SectionCompleteness.complete);

export const guidanceFor = (id: CoverageSectionId, characterName: string): string =>
    `${coverageSections.find(section => section.id === id)!.action.replace('{name}', characterName)}, then export again.`;

export interface CoverageSummary { fresh: number; total: number; characters: number }

export const summarize = (cellsByCharacter: Record<string, CoverageCell[]>): CoverageSummary => {
    const lists = Object.values(cellsByCharacter);
    const cells = lists.flat().filter(cell => cell.freshness !== undefined);
    return { fresh: cells.filter(cell => cell.freshness === 'fresh').length, total: cells.length, characters: lists.length };
};
