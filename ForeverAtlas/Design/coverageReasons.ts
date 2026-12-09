// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CoverageCell, CoverageSectionId } from '../Settings/Coverage/coverage';
import { dataQualityPath } from '../Settings/DataQuality/DataQualityContext';
import { presetStepPaths } from '../Onboarding/Presets/goalPresets';

/** Screen-level data areas that are not one addon section; they sit beside the per-character addon sections. */
export type ScreenSection =
    | 'characters' | 'today' | 'agenda' | 'inventory' | 'market' | 'professions' | 'workshop'
    | 'farming' | 'ledger' | 'progression' | 'recap' | 'collections';

/** A data section: an addon section captured per character, or a whole screen's data. */
export type DataSection = CoverageSectionId | ScreenSection;

/** Why data is missing. One vocabulary for every empty state and capture gap (B-345, B-393, ADR 0282). */
export type CoverageReason =
    | 'noImport' | 'neverCaptured' | 'stale' | 'addonSectionMissing' | 'sourceDisabled' | 'demoMode' | 'filtered';

/** What the lookup knows about a workspace; every field left out reads as "nothing known against it". */
export interface CoverageFacts {
    hasImport: boolean;
    isDemo?: boolean;
    /** The player switched the source of this section off. */
    disabledSections?: readonly DataSection[];
    /** The addon version in use cannot report this section. */
    unsupportedSections?: readonly DataSection[];
    /** Latest coverage cells by character id then section; see Data coverage. */
    cells?: Readonly<Record<string, Partial<Record<CoverageSectionId, CoverageCell>>>>;
}

/** The reason a section is empty. With a character the cell decides; without one, any character with the section decides. */
export const reasonFor = (facts: CoverageFacts, section: DataSection, characterId?: string): CoverageReason | undefined => {
    if (facts.isDemo) return 'demoMode';
    if (!facts.hasImport) return 'noImport';
    if (facts.disabledSections?.includes(section)) return 'sourceDisabled';
    if (facts.unsupportedSections?.includes(section)) return 'addonSectionMissing';
    const perCharacter = characterId ? [facts.cells?.[characterId]] : Object.values(facts.cells ?? {});
    const cells = perCharacter.map(sections => sections?.[section as CoverageSectionId]);
    if (cells.length === 0 || cells.every(cell => !cell?.observedAt)) return 'neverCaptured';
    if (cells.some(cell => cell?.freshness === 'fresh')) return undefined;
    return cells.some(cell => cell?.freshness === 'stale') ? 'stale' : undefined;
};

export type FixKind = 'import' | 'step' | 'dataQuality' | 'coverage' | 'settings' | 'clearFilter';

export interface Fix {
    kind: FixKind;
    /** Route to open; none when the fix is done on the screen itself (clearing a filter). */
    to?: string;
}

type PresetStep = keyof typeof presetStepPaths;

/** The onboarding preset step that captures a section; sections without one fall back to Data coverage. */
const stepFor: Partial<Record<DataSection, PresetStep>> = {
    characters: 'altImport', inventory: 'goldImport', bags: 'goldImport', bank: 'goldImport', currency: 'goldImport',
    market: 'auctionator', auctions: 'auctionator', professions: 'professionImport', workshop: 'professionImport',
    lockouts: 'lockoutImport', mounts: 'mountImport', collections: 'mountImport', progression: 'altImport',
};

/** The "fix this" action for a reason and section: an onboarding step, the data-quality inbox, Data coverage or settings. */
export const fixFor = (reason: CoverageReason, section?: DataSection): Fix => {
    switch (reason) {
        case 'noImport': case 'demoMode': return { kind: 'import', to: '/welcome' };
        case 'filtered': return { kind: 'clearFilter' };
        case 'sourceDisabled': return { kind: 'settings', to: '/settings' };
        case 'stale': return { kind: 'dataQuality', to: dataQualityPath };
        case 'addonSectionMissing': return { kind: 'coverage', to: '/settings/coverage' };
        case 'neverCaptured': {
            const step = section ? stepFor[section] : undefined;
            return step ? { kind: 'step', to: presetStepPaths[step] } : { kind: 'coverage', to: '/settings/coverage' };
        }
    }
};
