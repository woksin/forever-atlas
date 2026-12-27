// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../../AdapterDrift/Checking/Checking';
import { AllTheThingsImportViewModel } from './AllTheThingsImportViewModel';
import { ImportDriftNotices } from '../../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { accountsText } from '../../../accountsText';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../../Design/LabeledTextInput';
import { PreviewAllTheThings, type AttCategoryCount } from '../Previewing/Previewing';
import { ImportAllTheThings } from './Importing';
import './AllTheThingsImportPanel.css';
import '../../../../Agenda/agenda.css';

const counts = (categories: readonly AttCategoryCount[], empty: string) =>
    categories.map(category => `${category.category}: ${category.collectedCount}`).join(' · ') || empty;

export const AllTheThingsImportPanel = withViewModel<AllTheThingsImportViewModel, { workspaceId: Guid }>(
    AllTheThingsImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const { att: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand, , clearPreview] = PreviewAllTheThings.use();
    const [importCommand, , clearImport] = ImportAllTheThings.use();
    const { account, review, busy, error, notice, finding, canChooseFile } = viewModel;
    const messages = {
        tooLarge: text.tooLarge, unreadable: text.unreadable, previewFailed: text.previewFailed, importFailed: text.importFailed,
        unauthorized: text.unauthorized, accepted: text.accepted,
    };

    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, { drift: driftCommand, preview: previewCommand, clearPreview }, messages);
    };

    const accept = () => viewModel.accept(workspaceId, { import: importCommand, clearImport }, messages);

    return <Surface as='section' className='att-import agenda-panel'>
        <div className='att-import__body' aria-busy={busy}>
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            <h3 className='att-import__title'>{text.title}</h3>
            <p className='att-import__text'>{text.intro}</p>
            <LabeledTextInput label={text.alias} value={account} disabled={busy} maxLength={80} onChange={value => viewModel.changeAccount(value)} />
            <label className='att-import__file' aria-disabled={!canChooseFile || undefined}>
                <span>{text.choose}</span>
                <input className='att-import__file-input' type='file' accept='.lua' onChange={onFile} disabled={!canChooseFile} />
            </label>
            {notice && <div role='alert'><Message severity='success' text={notice} live={false} /></div>}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
            {review && <div className='att-import__review'>
                <p className='att-import__subtitle'>{format.fill(text.preview, { file: review.fileName, account: review.preview.account })}</p>
                <p className='att-import__text'>{format.fill(text.accountCache, { counts: counts(review.preview.accountCategories, text.noTables) })}</p>
                {review.preview.characters.map(character => <p key={character.characterKey} className='att-import__text'>
                    {format.fill(text.characterLine, { name: character.name ?? character.characterKey, realm: character.realm ? format.fill(text.realm, { realm: character.realm }) : '', counts: counts(character.categories, text.noTables) })}
                </p>)}
                {review.preview.alreadyImported ? <p className='att-import__text'>{text.alreadyImported}</p> : <>
                    <p className='att-import__text'>{text.replaces}</p>
                    <Button className='att-import__accept' onClick={accept} disabled={busy}>{text.import}</Button>
                </>}
            </div>}
        </div>
    </Surface>;
});
