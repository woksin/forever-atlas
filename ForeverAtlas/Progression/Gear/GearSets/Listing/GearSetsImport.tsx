// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId, useLayoutEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { ImportGearSets } from '../Importing/Importing';
import { PreviewGearSets } from '../Previewing/Previewing';
import { gearSetAddons } from './gearSetLabels';
import { gearText } from '../../gearText';
import { GearSetsImportViewModel, type GearSetsImportPorts } from './GearSetsImportViewModel';
import '../../Gear.css';

type GearSetsImportProps = { workspaceId: Guid; characterId: Guid; isDemo: boolean };

const GearSetsImportView = ({ viewModel, props: { workspaceId, characterId, isDemo } }: IViewContext<GearSetsImportViewModel, GearSetsImportProps>) => {
    const { import: text } = useTranslation(gearText);
    const drift = useAdapterDriftCheck();
    const [previewCommand, , clearPreviewCommand] = PreviewGearSets.use();
    const [importCommand, , clearImportCommand] = ImportGearSets.use();
    const inputId = useId();
    const { review, busy, done, error } = viewModel;

    useLayoutEffect(() => {
        viewModel.attach();
        return () => viewModel.detach();
    }, [viewModel]);

    if (isDemo) return <div role='alert'><Message severity='info' text={text.demo} live={false} /></div>;

    const ports: GearSetsImportPorts = {
        refusesDrift: (content, fileName) => drift.refuses(workspaceId, 'gear', [content], fileName),
        clearDrift: () => drift.clear(),
        workspaceId,
        characterId,
        preview: { command: previewCommand, clear: clearPreviewCommand },
        import: { command: importCommand, clear: clearImportCommand },
    };
    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (file) await viewModel.choose(file, ports, text);
    };

    const preview = review?.preview;
    const addon = preview ? gearSetAddons[Number(preview.source)] ?? text.theAddon : '';

    return (
        <div className='gear-stack'>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <h3 className='gear-heading'>{text.title}</h3>
            <p className='gear-text gear-muted'>
                {text.intro}
            </p>
            <div className='gear-row'>
                <label htmlFor={inputId}>{text.choose}</label>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </div>
            {busy && <p role='status' className='gear-text'>{text.working}</p>}
            {done && <div role='alert'><Message severity='success' text={text.done} live={false} /></div>}
            {error && <Message severity='error' text={error} />}
            {review && preview && (
                <div className='gear-stack'>
                    <h4 className='gear-heading'>{fillTemplate(text.preview, { file: review.fileName, addon, character: String(preview.characterName) })}</h4>
                    {preview.sets.length === 0
                        ? <div role='alert'><Message severity='warn' text={text.noSets} live={false} /></div>
                        : (
                            <ul aria-label={text.setsInFile} className='gear-list'>
                                {preview.sets.map((set, index) => (
                                    <li key={`${set.name}-${index}`}>{fillTemplate(text.setLine, { name: set.name, items: set.itemSlots, empty: set.emptySlots > 0 ? fillTemplate(text.setEmpty, { count: set.emptySlots }) : '' })}</li>
                                ))}
                            </ul>
                        )}
                    {preview.skipped.length > 0 && (
                        <p className='gear-text gear-muted'>
                            {fillTemplate(text.skipped, { list: preview.skipped.map(item => fillTemplate(text.skippedItem, { label: item.label, count: item.count })).join(', ') })}
                        </p>
                    )}
                    <div>
                        <Button disabled={!viewModel.canConfirm} onClick={() => { void viewModel.confirm(ports, text); }}>
                            {fillTemplate(text.confirm, { count: preview.sets.length, addon, replacing: preview.replacedCount > 0 ? fillTemplate(text.replacing, { count: preview.replacedCount }) : '' })}
                        </Button>
                    </div>
                </div>
            )}
        </div>
    );
};

export const GearSetsImport = withViewModel(GearSetsImportViewModel, GearSetsImportView);
