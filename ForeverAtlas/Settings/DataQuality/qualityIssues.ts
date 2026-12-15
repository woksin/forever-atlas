// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceAgeHours } from '../../Design/evidence';
import type { CharacterLinkSuggestion } from '../../Characters/Identity/Review/Review';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import type { settingsText } from '../settingsText';
import type { QualityIssue } from './DataQualityContext';
import type { dataQualityText } from './dataQualityText';
import { captureDetail } from '../Coverage/coverage';
import type { AdapterFileGap, CatalogGap, CoverageGap, MappingGap } from './Observing/Inbox';
import type { SharedMarketGap } from './Observing/SharedMarketGaps';

type IssueFormat = Pick<ReturnType<typeof useMessageFormat>, 'fill' | 'dateTime'> & {
    text: ReturnType<typeof dataQualityText.forLocale>;
};
type CoverageText = ReturnType<typeof settingsText.forLocale>['coverage'];
export const mappingIssues = (gaps: MappingGap[], { text, fill }: IssueFormat): QualityIssue[] =>
    gaps.map(character => ({
        id: `mapping:${character.characterId}`,
        title: fill(text.unmapped, { character: character.name.toString() }),
        description: text.mapCharacter,
        action: text.openMapping,
        path: '/settings#sources',
        subject: { characterId: character.characterId.toString(), caveat: 'unmapped' as const },
    }));

/** Suggested identity links (ADR 0160). The inbox only points at the review; a link is confirmed there, never here. */
export const identityIssues = (suggestions: CharacterLinkSuggestion[], { text, fill }: IssueFormat): QualityIssue[] =>
    suggestions.map(({ earlier, later }) => {
        const names = { earlier: earlier.name.toString(), later: later.name.toString() };
        return {
            id: `identity:${earlier.id}:${later.id}`,
            title: fill(text.possibleSame, names),
            description: fill(text.possibleSameDetails, names),
            action: text.openIdentity,
            path: '/characters#identity',
        };
    });

export const coverageIssues = (gaps: CoverageGap[], coverage: CoverageText, { text, fill }: IssueFormat, locale = 'en', limits?: EvidenceAgeHours): QualityIssue[] =>
    gaps.map(gap => {
        const section = coverage.sections[gap.section as keyof CoverageText['sections']];
        const age = assessEvidenceAge(gap.observedAt, 'characterSection', limits);
        return {
            id: `coverage:${gap.characterId}:${gap.section}`,
            title: fill(gap.missing ? text.missing : text.stale, { character: gap.name, section: section.label }),
            description: [
                fill(coverage.capture.afterStep, { step: fill(coverage.capture.steps[gap.step as keyof CoverageText['capture']['steps']], { name: gap.name }) }),
                captureDetail(gap.observedAt, gap.addonVersion ?? null, coverage.capture, fill, locale),
                ...evidenceAgeMarkers(age, locale),
            ].join(' '),
            action: text.openCoverage,
            path: '/settings/coverage',
            subject: { characterId: gap.characterId.toString(), caveat: gap.missing ? 'missingSection' as const : 'staleSection' as const },
        };
    });

export const catalogIssues = (gaps: CatalogGap[], { text, fill }: IssueFormat): QualityIssue[] =>
    gaps.map(({ kind, characterId, name, ids: { count, sample } }) => {
        const summary = fill(count > sample.length ? text.sampleIds : text.ids, { ids: sample.join(', '), count });
        const label = kind === 'itemIds' ? text.itemIds : kind === 'questIds' ? text.questIds : text.factionIds;
        const base = { id: `${kind}:${characterId}`, title: fill(label, { character: name }), subject: { characterId: characterId.toString(), caveat: 'unknownIds' as const } };
        return kind === 'itemIds'
            ? { ...base, description: fill(text.withGuidance, { summary, guidance: text.refreshItems }), action: text.openImport, path: '/settings#import-atlas' }
            : { ...base, description: fill(text.withGuidance, { summary, guidance: text.reviewCatalog }), action: text.openCharacter, path: `/characters/${characterId}` };
    });

export const fileIssues = (files: AdapterFileGap[], { text, fill, dateTime }: IssueFormat): QualityIssue[] =>
    files.map(({ addon, folder, file, scope, account, importPath, written, newest }) => ({
        id: `adapter:${folder}:${account}:${scope}:${file}`,
        title: fill(text.olderFile, { addon, file }),
        description: fill(text.fileDetails, { account, written: dateTime(new Date(written)), newest: dateTime(new Date(newest)) }),
        action: text.openAdapter,
        path: importPath,
    }));

export const skippedIssues = (gaps: SharedMarketGap[], { text, fill }: IssueFormat): QualityIssue[] =>
    gaps.map(({ id, provider, market, count, path }) => ({
        id: `skipped:${id}`,
        title: fill(count === 1 ? text.skippedOne : text.skipped, { source: provider, count }),
        description: fill(text.skippedDetails, { market }),
        action: text.openMarket,
        path,
    }));
