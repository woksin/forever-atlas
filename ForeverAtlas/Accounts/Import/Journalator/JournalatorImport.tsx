// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { JournalatorImportViewModel } from './JournalatorImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportFilePicker } from '../Upload/ImportFilePicker';
import { ImportNotice } from '../Upload/ImportNotice';
import { ImportJournalatorLog } from './Importing/Importing';
import { PreviewJournalatorLog } from './Previewing/Previewing';

export const JournalatorImport = withViewModel<JournalatorImportViewModel, { workspaceId?: string }>(
    JournalatorImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const accounts = useTranslation(accountsText);
    const { shared, journalator: text } = accounts;
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand] = PreviewJournalatorLog.use();
    const [importCommand] = ImportJournalatorLog.use();
    const { review, choices, busy, done, error, finding, chosen, duplicated, canConfirm } = viewModel;

    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, { drift: driftCommand, preview: previewCommand }, {
            tooLarge: format.fill(shared.tooLarge, { source: text.name, size: 4 }),
            previewFailed: format.fill(shared.previewFailed, { source: text.name }), unreadable: text.previewFailed,
        });
    };

    const confirm = () => viewModel.confirm(workspaceId, importCommand, text.importFailed);

    const preview = review?.preview;
    return (
        <div className='import-form'>
            <p className='import-form__text import-form__text--muted'>{text.intro}</p>
            {!workspaceId && <ImportNotice severity='info' text={text.noWorkspace} />}
            <ImportFilePicker label={text.choose} accept='.lua' disabled={!workspaceId || busy} onChange={onFile} />
            {busy && !review && <p className='import-form__text import-form__text--muted'>{accounts.upload.reading}</p>}
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            {error && <ImportNotice severity='error' text={error} />}
            {done && <ImportNotice severity='success' text={text.complete} />}
            {preview && (
                <Surface className='import-form__panel'>
                    <h6 className='import-form__heading'>{text.heading}</h6>
                    {preview.skippedRows > 0 && <ImportNotice severity='warn' text={format.fill(text.skippedRows, { count: preview.skippedRows })} />}
                    {preview.unsupportedSections > 0 && <ImportNotice severity='warn' text={format.fill(text.unsupportedSections, { count: preview.unsupportedSections })} />}
                    {preview.characters.map(character => (
                        <div key={character.key} className='import-form__item'>
                            <p className='import-form__text import-form__text--strong'>{character.name} · {character.realm}</p>
                            <p className='import-form__text import-form__text--muted import-form__text--small'>
                                {format.fill(text.activity, { sales: character.sales, purchases: character.purchases,
                                    expirations: character.expirations, cancellations: character.cancellations, postings: character.postings,
                                    vendorSales: character.vendorSales, vendorPurchases: character.vendorPurchases })}
                            </p>
                            <p className='import-form__text import-form__text--muted import-form__text--small'>
                                {new Date(character.firstAt).toLocaleDateString(format.locale)} – {new Date(character.lastAt).toLocaleDateString(format.locale)}
                            </p>
                            <LabeledDropdown label={format.fill(shared.characterFor, { name: character.name })} value={choices[character.key] ?? ''} disabled={busy}
                                onChange={value => viewModel.choose(character.key, value)} className='import-form__select' width='420px'
                                options={[
                                    { value: '', label: shared.skip },
                                    ...character.targets.map(target => ({ value: target.id.toString(), label: `${target.name} · ${target.region} / ${target.ruleset}` })),
                                ]} />
                            {character.targets.length === 0 && <p className='import-form__text import-form__text--muted import-form__text--small'>{text.noEligible}</p>}
                        </div>
                    ))}
                    {duplicated && <ImportNotice severity='warn' text={shared.duplicated} />}
                    <div className='import-form__row'>
                        <Button variant='solid' onClick={confirm} disabled={!canConfirm}>
                            {busy ? accounts.upload.importing : format.fill(shared.confirm, { count: chosen.length })}
                        </Button>
                        <Button variant='ghost' onClick={() => viewModel.cancel()} disabled={busy}>{accounts.upload.cancel}</Button>
                    </div>
                </Surface>
            )}
        </div>
    );
});
