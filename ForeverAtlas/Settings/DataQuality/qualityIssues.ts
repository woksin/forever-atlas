// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterIdentityReview } from '../../Characters/Identity/Review/Review';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import type { SourceHealth } from '../../Market/Sources/Health/Health';
import { needsCharacterMapping } from '../../Onboarding/Setup/Mapping/needsCharacterMapping';
import { cellOf, coverageSections } from '../Coverage/coverage';
import type { settingsText } from '../settingsText';
import type { QualityIssue } from './DataQualityContext';
import type { dataQualityText } from './dataQualityText';
import type { CharacterQualityEvidence } from './Observing/Observing';
import type { olderAdapterFiles } from './olderAdapterFiles';

type IssueFormat = Pick<ReturnType<typeof useMessageFormat>, 'fill' | 'dateTime'> & {
    text: ReturnType<typeof dataQualityText.forLocale>;
};
type CoverageText = ReturnType<typeof settingsText.forLocale>['coverage'];
const marketImportPath = (source: SourceHealth) => {
    if (source.providerId === 'ahdb-scan') return '/settings#import-ahdb';
    if (source.providerId === 'auctioneer-classic-era-scan') return '/settings#import-auctioneer';
    return `/market?tab=sources&market=${encodeURIComponent(source.marketKey)}`;
};

export const mappingIssues = (roster: CharacterDirectoryEntry[], { text, fill }: IssueFormat): QualityIssue[] =>
    roster.filter(needsCharacterMapping).map(character => ({
        id: `mapping:${character.id}`,
        title: fill(text.unmapped, { character: character.name.toString() }),
        description: text.mapCharacter,
        action: text.openMapping,
        path: '/settings#sources',
    }));

/** Suggested identity links (ADR 0160). The inbox only points at the review; a link is confirmed there, never here. */
export const identityIssues = (review: CharacterIdentityReview | undefined, { text, fill }: IssueFormat): QualityIssue[] =>
    (review?.suggestions ?? []).map(({ earlier, later }) => {
        const names = { earlier: earlier.name.toString(), later: later.name.toString() };
        return {
            id: `identity:${earlier.id}:${later.id}`,
            title: fill(text.possibleSame, names),
            description: fill(text.possibleSameDetails, names),
            action: text.openIdentity,
            path: '/characters#identity',
        };
    });

export const coverageIssues = (character: CharacterQualityEvidence, coverage: CoverageText, { text, fill }: IssueFormat, now: Date): QualityIssue[] => {
    const readings = new Map(character.readings.map(reading => [reading.section, reading]));
    return coverageSections.flatMap(({ id, exposed }) => {
        const reading = readings.get(id);
        if (!exposed || !reading) return [];
        const { freshness } = cellOf(id, reading, undefined, now);
        if (freshness !== 'none' && freshness !== 'stale') return [];
        const section = coverage.sections[id];
        return [{
            id: `coverage:${character.characterId}:${id}`,
            title: fill(freshness === 'none' ? text.missing : text.stale, { character: character.name, section: section.label }),
            description: fill(coverage.guidance, { action: fill(section.action, { name: character.name }) }),
            action: text.openCoverage,
            path: '/settings/coverage',
        }];
    });
};

const idKinds = ['itemIds', 'questIds', 'factionIds'] as const;
export const catalogIssues = (character: CharacterQualityEvidence, { text, fill }: IssueFormat): QualityIssue[] =>
    idKinds.filter(kind => character[kind].count > 0).map(kind => {
        const { count, sample } = character[kind];
        const summary = fill(count > sample.length ? text.sampleIds : text.ids, { ids: sample.join(', '), count });
        const label = { character: character.name };
        const base = { id: `${kind}:${character.characterId}`, title: fill(text[kind], label) };
        return kind === 'itemIds'
            ? { ...base, description: fill(text.withGuidance, { summary, guidance: text.refreshItems }), action: text.openImport, path: '/settings#import-atlas' }
            : { ...base, description: fill(text.withGuidance, { summary, guidance: text.reviewCatalog }), action: text.openCharacter, path: `/characters/${character.characterId}` };
    });

export const fileIssues = (files: ReturnType<typeof olderAdapterFiles>, { text, fill, dateTime }: IssueFormat): QualityIssue[] =>
    files.map(({ addon, file, path, written, newest }) => ({
        id: `adapter:${addon.folder}:${file.account}:${file.scope}:${file.name}`,
        title: fill(text.olderFile, { addon: addon.known?.name ?? addon.folder, file: file.name }),
        description: fill(text.fileDetails, { account: file.account, written: dateTime(new Date(written)), newest: dateTime(new Date(newest)) }),
        action: text.openAdapter,
        path,
    }));

export const skippedIssues = (sources: SourceHealth[], { text, fill }: IssueFormat): QualityIssue[] =>
    sources.flatMap(source => {
        const count = source.rejectedRows;
        if (source.isFixture) return [];
        if (count == null || count <= 0) return [];
        const provider = source.providerId.toString();
        return [{
            id: `skipped:${source.id}`,
            title: fill(count === 1 ? text.skippedOne : text.skipped, { source: provider, count }),
            description: fill(text.skippedDetails, { market: source.providerMarketKey }),
            action: text.openMarket,
            path: marketImportPath(source),
        }];
    });
