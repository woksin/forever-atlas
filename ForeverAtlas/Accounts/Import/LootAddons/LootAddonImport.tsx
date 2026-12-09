// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ChangeEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportFilePicker } from '../Upload/ImportFilePicker';
import { ImportNotice } from '../Upload/ImportNotice';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { LootAddonImportViewModel } from './LootAddonImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { ImportLootAddon } from './Importing/Importing';
import { PreviewLootAddon } from './Previewing/Previewing';
import { lootAddonText } from './lootAddonText';

export const lootAddonNames: Readonly<Record<string, string>> = { gargul: 'Gargul', rclootcouncil: 'RCLootCouncil Classic' };

export const LootAddonImport = withViewModel<LootAddonImportViewModel, { workspaceId?: string }>(
    LootAddonImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const text = useTranslation(lootAddonText);
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [preview] = PreviewLootAddon.use();
    const [record] = ImportLootAddon.use();
    const { adapter, review, busy, done, error, finding, unmatchedReserveRows: unmatched } = viewModel;

    const read = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, { drift: driftCommand, preview },
            { tooLarge: text.tooLarge, unreadable: text.unreadable, previewFailed: text.previewFailed });
    };

    const confirm = () => viewModel.confirm(workspaceId, record, text.importFailed);

    return <div className='import-form'>
        <p className='import-form__text import-form__text--muted'>{text.help}</p>
        <LabeledDropdown label={text.adapter} value={adapter} disabled={busy} className='import-form__select' width='320px'
            onChange={next => viewModel.chooseAdapter(next)}
            options={Object.entries(lootAddonNames).map(([id, name]) => ({ value: id, label: name }))} />
        <ImportFilePicker label={text.choose} accept='.lua' disabled={!workspaceId || busy} onChange={read} />
        <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
        {error && <ImportNotice severity='error' text={error} />}
        {done && <ImportNotice severity='success' text={text.accepted} />}
        {unmatched > 0 && <p className='import-form__text'>{format.fill(text.unmatchedReserves, { count: format.number(unmatched) })}</p>}
        {review && <div className='import-form__item'>
            <p className='import-form__text'>{format.fill(text.preview, { version: review.result.schemaVersion, bytes: format.number(review.result.fileBytes) })}</p>
            {review.result.characters.map((character, index) => <p key={`${character.name}-${index}`} className='import-form__text'>
                {format.fill(text.counts, { name: character.name, awards: character.awards, reserves: character.softReserves })}
            </p>)}
            {review.result.characters.length === 0 ? <p className='import-form__text'>{text.noMatches}</p> : <>
                <p className='import-form__text import-form__text--small'>{text.retention}</p>
                <Button variant='solid' disabled={busy} onClick={confirm}>{text.confirm}</Button>
            </>}
        </div>}
    </div>;
});
