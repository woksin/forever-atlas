// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { ArchiveProductionPlan } from '../Archiving/Archiving';
import { RenameProductionPlan } from '../Renaming/Renaming';
import { SavedPlan } from './Listing';
import { SavedPlanActionsViewModel } from './SavedPlanActionsViewModel';
import { workshopText } from '../../workshopText';
import '../../workshop.css';

export const SavedPlanActions = withViewModel<SavedPlanActionsViewModel, { saved: SavedPlan }>(
    SavedPlanActionsViewModel, ({ viewModel, props: { saved } }) => {
        const { actions: text } = useTranslation(workshopText);
        const nameId = useId();
        const [rename, setRename] = RenameProductionPlan.use();
        const [archive, setArchive] = ArchiveProductionPlan.use();
        const [confirm] = useConfirmationDialog();
        const plan = { workspaceId: saved.workspaceId, planId: saved.id };

        return <>
            <form className='workshop-form' onSubmit={event => { event.preventDefault(); void viewModel.rename(plan, rename, setRename, text.failure); }}>
                <div className='workshop-field'>
                    <label className='workshop-field__label' htmlFor={nameId}>{text.planName}</label>
                    <TextInput id={nameId} value={viewModel.draft ?? saved.name} onChange={value => viewModel.setDraft(value)} maxLength={120} />
                </div>
                <Button type='submit' variant='outline' disabled={!viewModel.canRename(saved.name)}>{text.rename}</Button>
                <Button type='button' variant='ghost' disabled={viewModel.busy}
                    onClick={() => {
                        void viewModel.archive(plan, archive, setArchive,
                            async () => await confirm(text.archiveTitle, text.archiveBody, DialogButtons.YesNo) === DialogResult.Yes, text.failure);
                    }}>{text.archive}</Button>
            </form>
            {viewModel.confirmationFailed && <Message severity='error' text={text.confirmFailed} />}
            {viewModel.command.errors.length > 0 && <Message severity='error' text={viewModel.command.errors.join(' ')} />}
        </>;
    });
