// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { useId, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { FoldedSection } from '../../../Design/FoldedSection';
import { GatherMateImportViewModel } from './GatherMateImportViewModel';
import { ImportGatherMateNodes } from './Importing';
import { farmingText } from '../../farmingText';
import './GatherMateImport.css';

const GatherMateImportView = ({ viewModel, props: { workspaceId, isDemo } }:
    IViewContext<GatherMateImportViewModel, { workspaceId: string; isDemo: boolean }>) => {
    const drift = useAdapterDriftCheck();
    const [command, , clearCommand] = ImportGatherMateNodes.use();
    const inputId = useId();
    const [choice, setChoice] = useState<boolean>();
    const { gatherImport } = useTranslation(farmingText);
    const { file, pending, message, error } = viewModel;

    return (
        <FoldedSection titleId='import-gathermate2' title={gatherImport.title} level='h2' choice={choice} onChoose={setChoice}
            sign={error || drift.finding ? 'problem' : file && !message ? 'unsaved' : undefined}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <p className='gather-mate-import__intro'>
                {gatherImport.intro}
            </p>
            {isDemo
                ? <div role='alert'><Message severity='info' text={gatherImport.demo} live={false} /></div>
                : <div className='gather-mate-import__file'>
                    <label htmlFor={inputId}>{gatherImport.fileLabel}</label>
                    <input id={inputId} type='file' accept='.lua' disabled={pending} onChange={event => viewModel.choose(event.currentTarget.files?.[0])} />
                    <Button variant='outline' disabled={!file || pending} onClick={() => { void viewModel.importFile(workspaceId, command, drift, gatherImport, clearCommand); }}>
                        {pending ? gatherImport.importing : gatherImport.importAction}
                    </Button>
                </div>}
            {message && <div role='alert'><Message severity='success' text={message} live={false} /></div>}
            {error && <Message severity='error' text={error} />}
        </FoldedSection>
    );
};

export const GatherMateImport = withViewModel(GatherMateImportViewModel, GatherMateImportView);
