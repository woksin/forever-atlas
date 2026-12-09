// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { formatCopper } from '../../../Design/format';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { dataQualityPath } from '../../../Settings/DataQuality/DataQualityContext';
import { ImportConflictsForDiff } from '../Conflicts/ImportConflictsPanel';
import type { ImportBatch } from '../History/History';
import { ImportDiffForBatch, type ImportDiffCharacterGroup, type ImportSectionDiff } from './Diff';
import { ImportDiffSection } from './ImportDiffSection';
import { ImportDiffState } from './ImportDiffState';
import { importDiffText } from './importDiffText';
import './ImportDiffPanel.css';

const SectionChange = ({ section }: { section: ImportSectionDiff }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const amount = (value?: number) => value == null ? '' : section.section === ImportDiffSection.gold
        ? formatCopper(value, format.locale)
        : value.toLocaleString(format.locale);
    const values = { previous: amount(section.previous), current: amount(section.current) };
    const message = {
        [ImportDiffState.changed]: section.previous === section.current ? text.sameCount : text.changed,
        [ImportDiffState.unchanged]: text.unchanged,
        [ImportDiffState.noBaseline]: text.first,
        [ImportDiffState.notObserved]: text.missing,
        [ImportDiffState.limitedEvidence]: text.limited,
        [ImportDiffState.reportedChange]: section.previous === section.current ? text.reportedSameCount : text.reportedChange,
    }[section.state];
    return <li>{format.fill(text.label, {
        section: text.sections[ImportDiffSection[section.section] as keyof typeof text.sections],
        value: format.fill(message, values),
    })}</li>;
};

const CharacterChanges = ({ group }: { group: ImportDiffCharacterGroup }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const changed = group.observations.reduce((count, character) => count + character.sections.filter(section =>
        section.state === ImportDiffState.changed || section.state === ImportDiffState.reportedChange).length, 0);
    const summary = changed > 0
        ? format.fill(changed === 1 ? text.characterChangedOne : text.characterChanged, { name: group.name, count: changed })
        : group.name;
    return (
        <details>
            <summary className='import-diff__summary'>{summary}</summary>
            {group.observations.map(character => (
                <div key={character.id.toString()} className='import-diff__observation'>
                    {character.id.toString() !== group.id.toString() && <h6 className='import-diff__heading'>
                        {format.fill(text.alias, { name: character.name })}
                    </h6>}
                    {character.observedInCurrent
                        ? <ul className='import-diff__list'>
                            {character.sections.map(section => <SectionChange key={section.section} section={section} />)}
                        </ul>
                        : <p className='import-diff__text'>{format.fill(text.notObservedCharacter, { name: character.name })}</p>}
                </div>
            ))}
        </details>
    );
};

export const ImportDiffPanel = ({ workspaceId, batchKey, isDemo, warnings = [] }: {
    workspaceId: string; batchKey: string; isDemo?: boolean; warnings?: readonly string[];
}) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const [result] = ImportDiffForBatch.use({ workspaceId: Guid.parse(workspaceId), batchKey });
    const diff = result.isReady && result.hasData ? result.data : undefined;

    return (
        <section className='import-diff'>
            <div className='import-diff__header'>
                <h2 className='import-diff__title'>{text.title}</h2>
                {isDemo && <Tag severity='warn' value={text.demo} />}
            </div>
            {warnings.length > 0 && <div>
                <h6 className='import-diff__heading'>{text.reviewNotes}</h6>
                <ul className='import-diff__list'>{warnings.map(warning => <li key={warning}>{warning}</li>)}</ul>
            </div>}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={!diff?.characters.length} emptyMessage={text.noCharacters}>
                {diff && <>
                    <p className='import-diff__text import-diff__text--muted'>
                        {diff.previousImportedAt == null ? text.noBaseline : format.fill(text.comparedWith, { time: format.instant(diff.previousImportedAt) })}
                    </p>
                    <p className='import-diff__text import-diff__text--muted'>{text.evidence}</p>
                    {diff.characters.map(group => <CharacterChanges key={group.id.toString()} group={group} />)}
                </>}
            </QueryState>
            {!isDemo && <ImportConflictsForDiff key={`${workspaceId}:${batchKey}`} workspaceId={workspaceId} batchKey={batchKey} />}
            <RouterLink className='import-diff__link' to={dataQualityPath}>{text.dataQuality}</RouterLink>
        </section>
    );
};

// The separately mapped inventory adapters do not record account character snapshots.
const inventoryOnlySources = new Set(['bagsync', 'syndicator', 'datastore']);

export const CoverageImportDiff = ({ workspaceId, batches }: { workspaceId: string; batches: readonly ImportBatch[] }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const [selectedId, setSelectedId] = useState<string>('');
    const options = batches.filter(batch => !inventoryOnlySources.has(batch.sourceName)).sort((left, right) => +right.importedAt - +left.importedAt);
    const selected = options.find(batch => batch.id.toString() === selectedId) ?? options[0];
    if (!selected) return null;

    return (
        <div className='import-diff'>
            <LabeledDropdown label={text.batch} value={selected.id.toString()} onChange={setSelectedId} className='import-diff__batch'
                options={options.map(batch => ({
                    value: batch.id.toString(),
                    label: format.fill(text.batchOption, { source: batch.sourceName, time: format.instant(batch.importedAt) }),
                }))} />
            <ImportDiffPanel key={selected.id.toString()} workspaceId={workspaceId} batchKey={selected.batchKey} isDemo={selected.isDemo} />
        </div>
    );
};
