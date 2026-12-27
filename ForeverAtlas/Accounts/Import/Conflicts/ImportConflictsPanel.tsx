// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Surface } from '@cratis/components/Common';
import { Chip, Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ImportDiffSection } from '../Diff/ImportDiffSection';
import { importDiffText } from '../Diff/importDiffText';
import { ImportHistory } from '../History/History';
import { ImportConflictsForBatch, type ConflictObservation, type ImportSectionConflict } from './Conflicts';
import { ImportMergeReason } from './ImportMergeReason';
import { importConflictsText } from './importConflictsText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import './ImportConflictsPanel.css';
import '../../../Agenda/agenda.css';

const Observation = ({ title, observation, kept }: { title: string; observation: ConflictObservation; kept: boolean }) => {
    const text = useTranslation(importConflictsText);
    const format = useMessageFormat();
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'long' });
    const instant = (value: Date | string) => date.format(new Date(value));
    return (
        <div className='import-conflicts__observation'>
            <p className='import-conflicts__title'>{title}</p>
            <p className='import-conflicts__detail'>{format.fill(text.times, {
                observed: observation.observedAt ? instant(observation.observedAt) : text.unknown,
                exported: observation.exportedAt ? instant(observation.exportedAt) : text.unknown,
                received: instant(observation.receivedAt),
            })}</p>
            <p className='import-conflicts__detail'>{format.fill(text.provenance, {
                source: observation.exportSource, sectionSource: observation.sectionSource || text.unknown,
                generation: observation.generation?.toLocaleString(format.locale) ?? text.unknown,
            })}</p>
            <div className='import-conflicts__chips'>
                <CompletenessChip completeness={observation.completeness} />
                {kept && <span className='import-conflicts__chip' data-tone='primary'><Chip label={text.kept} /></span>}
                {observation.futureDated && <span className='import-conflicts__chip' data-tone='warning'><Chip label={text.futureDated} /></span>}
                {observation.viaConnector != null && <span className='import-conflicts__chip'><Chip label={observation.viaConnector ? text.connector : text.manual} /></span>}
                {observation.exportDevice && <span className='import-conflicts__chip'><Chip label={format.fill(text.device, { id: observation.exportDevice })} /></span>}
            </div>
        </div>
    );
};

const Conflict = ({ workspaceId, row }: { workspaceId: Guid; row: ImportSectionConflict }) => {
    const text = useTranslation(importConflictsText);
    const { sections } = useTranslation(importDiffText);
    const format = useMessageFormat();
    const otherSource = (row.keptIncoming ? row.prior : row.incoming).sectionSource;
    const section = sections[ImportDiffSection[row.section] as keyof typeof sections];
    const reason = text.reasons[ImportMergeReason[row.reason] as keyof typeof text.reasons];
    return (
        <li className='import-conflicts__item'>
            <Surface as='div' className='import-conflicts__conflict agenda-panel'>
                <h3 className='import-conflicts__heading'>{row.name} · {section}</h3>
                <p className='import-conflicts__detail'>{reason}</p>
                <div className='import-conflicts__observations'>
                    <Observation title={text.prior} observation={row.prior} kept={!row.keptIncoming} />
                    <Observation title={text.incoming} observation={row.incoming} kept={row.keptIncoming} />
                </div>
                {row.canReviewOtherSource
                    ? <>
                        <p className='import-conflicts__detail import-conflicts__muted'>{text.reviewNote}</p>
                        <AtlasLinkButton to={`/characters/${row.characterId}?workspace=${workspaceId}#section-sources`} size='small' className='import-conflicts__review'>{format.fill(text.review, { source: otherSource ?? text.unknown })}</AtlasLinkButton>
                    </>
                    : <p className='import-conflicts__detail import-conflicts__muted'>{text.noPin}</p>}
            </Surface>
        </li>
    );
};

const ConflictsForBatch = ({ workspaceId, batchKey }: { workspaceId: Guid; batchKey: string }) => {
    const text = useTranslation(importConflictsText);
    const [result] = ImportConflictsForBatch.use({ workspaceId, batchKey });
    const batch = result.isReady && result.hasData ? result.data : undefined;
    return (
        <div className='import-conflicts__stack'>
            <p className='import-conflicts__detail import-conflicts__muted'>{text.evidence}</p>
            {batch?.futureDated && <div role='alert'><Message severity='warn' text={text.clockWarning} live={false} /></div>}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                hasData={result.hasData} isEmpty={!batch?.conflicts.length} emptyMessage={batch?.available ? text.empty : text.unavailable}>
                <ul className='import-conflicts__list'>
                    {batch?.conflicts.map((row, index) => <Conflict key={`${row.characterId}:${row.section}:${index}`} workspaceId={workspaceId} row={row} />)}
                </ul>
            </QueryState>
        </div>
    );
};

export const ImportConflictsForDiff = ({ workspaceId, batchKey }: { workspaceId: string; batchKey: string }) => {
    const text = useTranslation(importConflictsText);
    const [isOpen, setOpen] = useState(false);
    return (
        <details onToggle={event => setOpen(event.currentTarget.open)}>
            <summary className='import-conflicts__summary import-conflicts__summary--strong'>{text.title}</summary>
            {isOpen && <ConflictsForBatch workspaceId={Guid.parse(workspaceId)} batchKey={batchKey} />}
        </details>
    );
};

const ConflictBatchPicker = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(importConflictsText);
    const format = useMessageFormat();
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'long' });
    const [selectedId, setSelectedId] = useState('');
    const [history] = ImportHistory.use({ workspaceId });
    const batches = (history.data ?? []).filter(batch => !batch.isDemo && batch.workspaceId.toString() === workspaceId.toString())
        .sort((left, right) => +right.importedAt - +left.importedAt);
    const batch = batches.find(row => row.id.toString() === selectedId) ?? batches[0];
    return (
        <div className='import-conflicts__stack import-conflicts__picker'>
            <QueryState isReady={history.isReady} isPerforming={history.isPerforming} isAuthorized={history.isAuthorized} isSuccess={history.isSuccess}
                hasData={history.hasData} isEmpty={!batch} emptyMessage={text.noBatches}>
                {batch && <>
                    <LabeledDropdown className='import-conflicts__batch' label={text.batch} value={batch.id.toString()} onChange={setSelectedId}
                        options={batches.map(option => ({
                            value: option.id.toString(),
                            label: format.fill(text.batchOption, { source: option.sourceName, received: date.format(new Date(option.importedAt)) }),
                        }))} />
                    <ConflictsForBatch key={batch.id.toString()} workspaceId={workspaceId} batchKey={batch.batchKey} />
                </>}
            </QueryState>
        </div>
    );
};

export const ImportConflictsInInbox = () => {
    const text = useTranslation(importConflictsText);
    const { selected } = useSelectedWorkspace();
    const [isOpen, setOpen] = useState(false);
    if (!selected || selected.isDemo) return null;

    return (
        <details open={isOpen} onToggle={event => setOpen(event.currentTarget.open)}>
            <summary className='import-conflicts__summary import-conflicts__summary--heading'>{text.title}</summary>
            {isOpen && <ConflictBatchPicker key={selected.id.toString()} workspaceId={selected.id} />}
        </details>
    );
};
