// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { DataStoreImportViewModel } from './DataStoreImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { formatCopper } from '../../../Design/format';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportDataStoreInventory } from './Importing/Importing';
import { PreviewDataStoreInventory, type DataStorePreviewCharacter, type DataStoreTarget } from './Previewing/Previewing';
import './DataStoreImport.css';
import '../../../Agenda/agenda.css';

type DataStoreText = Record<string, string>;
type Format = ReturnType<typeof useMessageFormat>;

const holdings = (character: DataStorePreviewCharacter, text: DataStoreText, format: Format) => [
    character.bagStacks != null && format.fill(text.bags, { count: character.bagStacks }),
    character.bankStacks != null && format.fill(text.bank, { count: character.bankStacks }),
    character.mailStacks != null && format.fill(text.mail, { count: character.mailStacks }),
    character.auctionListings != null && format.fill(text.auctions, { count: character.auctionListings }),
    character.money != null && formatCopper(Number(character.money), format.locale),
    character.currencies != null && format.fill(text.currencies, { count: character.currencies }),
].filter(Boolean).join(' · ');

const nameFor = (character: DataStorePreviewCharacter, text: DataStoreText, format: Format) =>
    format.fill(text.record, { name: character.name, realm: character.realm || text.blankRealm, id: character.dataStoreId });

const targetLabel = (target: DataStoreTarget, text: DataStoreText, format: Format) =>
    format.fill(text.target, {
        name: target.name, class: target.class ? ` · ${target.class}` : '',
        level: target.level != null ? format.fill(text.levelPart, { level: target.level }) : '', region: target.region, ruleset: target.ruleset,
    });

export const DataStoreImportPanel = withViewModel<DataStoreImportViewModel, { workspaceId?: string }>(
    DataStoreImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const accounts = useTranslation(accountsText);
    const text = accounts.dataStore;
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand] = PreviewDataStoreInventory.use();
    const [importCommand] = ImportDataStoreInventory.use();
    const { review, choices, busy, done, error, finding, chosen, duplicated } = viewModel;

    const onFiles = (event: ChangeEvent<HTMLInputElement>) => {
        const selected = Array.from(event.currentTarget.files ?? []);
        event.currentTarget.value = '';
        void viewModel.load(selected, workspaceId, { drift: driftCommand, preview: previewCommand },
            { tooLarge: text.tooLarge, previewFailed: text.previewFailed, unreadable: text.unreadable });
    };

    const confirm = () => viewModel.confirm(workspaceId, importCommand, text.importFailed);

    const preview = review?.preview;
    return (
        <div className='datastore-import'>
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            <p className='datastore-import__muted'>
                {text.intro}
            </p>
            <label className='datastore-import__file' aria-disabled={!workspaceId || busy || undefined}>
                <span>{text.choose}</span>
                <input className='datastore-import__file-input' type='file' accept='.lua' multiple disabled={!workspaceId || busy} onChange={onFiles} />
            </label>
            {busy && !review && <p className='datastore-import__muted'>{accounts.upload.reading}</p>}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
            {done && <div role='alert'><Message severity='success' text={text.recorded} live={false} /></div>}
            {preview && (
                <Surface as='section' className='datastore-import__review agenda-panel'>
                    <div role='alert'><Message severity='info' text={text.guidance} live={false} /></div>
                    {!preview.characters.some(character => character.hasInventory) && <p className='datastore-import__body'>{text.noInventory}</p>}
                    {preview.targets.length === 0 && <p className='datastore-import__body'>{text.noTargets}</p>}
                    {preview.characters.map(character => (
                        <div key={character.dataStoreId} className='datastore-import__character'>
                            <p className='datastore-import__name'>{nameFor(character, text, format)}</p>
                            <p className='datastore-import__detail'>{holdings(character, text, format) || text.noSupported}</p>
                            {character.hasInventory && preview.targets.length > 0 && (
                                <LabeledDropdown label={format.fill(text.characterFor, { name: nameFor(character, text, format) })}
                                    value={choices[character.dataStoreId] ?? ''} disabled={busy} width='min(100%, 520px)'
                                    onChange={next => viewModel.choose(character.dataStoreId, next)}
                                    options={[
                                        { value: '', label: text.skip },
                                        ...preview.targets.map(target => ({ value: target.id.toString(), label: targetLabel(target, text, format) })),
                                    ]} />
                            )}
                        </div>
                    ))}
                    {duplicated && <div role='alert'><Message severity='warn' text={text.duplicated} live={false} /></div>}
                    <div className='datastore-import__actions'>
                        <Button onClick={confirm} disabled={busy || !chosen.length || duplicated}>
                            {busy ? accounts.upload.importing : format.fill(text.confirm, { count: chosen.length })}
                        </Button>
                        <Button variant='ghost' onClick={() => viewModel.cancel()} disabled={busy}>{accounts.upload.cancel}</Button>
                    </div>
                </Surface>
            )}
        </div>
    );
});
