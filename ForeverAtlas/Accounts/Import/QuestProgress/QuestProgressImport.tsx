// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { QuestProgressImportViewModel } from './QuestProgressImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import { Button } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportFilePicker } from '../Upload/ImportFilePicker';
import { ImportNotice } from '../Upload/ImportNotice';
import '../Upload/ImportForm.css';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { ImportQuestProgress } from './Importing/Importing';
import { PreviewQuestProgress } from './Previewing/Previewing';

export const QuestProgressImport = withViewModel<QuestProgressImportViewModel, { workspaceId?: string }>(
    QuestProgressImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const { quest: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand] = PreviewQuestProgress.use();
    const [importCommand] = ImportQuestProgress.use();
    const { review, sourceCharacter, target, busy, done, error, finding, canConfirm } = viewModel;
    const targets = characters.data.filter(character => !character.isDemo);

    const chooseFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, { drift: driftCommand, preview: previewCommand },
            { tooLarge: text.tooLarge, previewFailed: text.previewFailed, unreadable: text.unreadable });
    };

    const confirm = () => viewModel.confirm(workspaceId, importCommand, text.importFailed);

    return (
        <div className='import-form'>
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            <p className='import-form__text import-form__text--muted'>
                {text.intro}
            </p>
            <ImportFilePicker label={text.choose} accept='.lua' disabled={!workspaceId || busy} onChange={chooseFile} />
            {error && <ImportNotice severity='error' text={error} />}
            {done && <ImportNotice severity='success' text={text.recorded} />}
            {review && <>
                <h6 className='import-form__heading'>{format.fill(text.source, { source: review.preview.source })}</h6>
                <LabeledDropdown label={text.fileCharacter} value={sourceCharacter} disabled={busy}
                    onChange={next => viewModel.chooseSource(next)}
                    options={review.preview.characters.map(character => ({
                        value: character.key,
                        label: format.fill(text.completed, { key: character.key, count: character.completedCount }),
                    }))} />
                {targets.length === 0 && <ImportNotice severity='info' text={text.noTargets} />}
                <LabeledDropdown label={text.atlasCharacter} value={target} disabled={busy || targets.length === 0}
                    onChange={next => viewModel.chooseTarget(next)}
                    options={targets.map(character => ({
                        value: character.id.toString(),
                        label: `${character.name} · ${character.region} / ${character.ruleset}`,
                    }))} />
                <Button variant='solid' disabled={!canConfirm} onClick={confirm}>
                    {text.confirm}
                </Button>
            </>}
        </div>
    );
});
