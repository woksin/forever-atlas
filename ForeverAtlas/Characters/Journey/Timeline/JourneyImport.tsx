// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { ImportAutoBiographerJourney } from '../Importing/Importing';
import { PreviewAutoBiographerJourney } from '../Previewing/Previewing';
import { JourneyMomentKind } from '../JourneyMomentKind';
import { JourneyImportViewModel } from './JourneyImportViewModel';
import './JourneyPanel.css';

type Props = { characterId: string; workspaceId: string; isDemo: boolean };

const kindKeys: Record<number, 'kindLevels' | 'kindDeaths' | 'kindZones' | 'kindSubzones' | 'kindQuests' | 'kindBosses'> = {
    [JourneyMomentKind.levelReached]: 'kindLevels',
    [JourneyMomentKind.died]: 'kindDeaths',
    [JourneyMomentKind.zoneFirstVisited]: 'kindZones',
    [JourneyMomentKind.subZoneFirstVisited]: 'kindSubzones',
    [JourneyMomentKind.questTurnedIn]: 'kindQuests',
    [JourneyMomentKind.bossKilled]: 'kindBosses',
};

export const JourneyImport = withViewModel<JourneyImportViewModel, Props>(JourneyImportViewModel, ({ viewModel: journey, props: { characterId, workspaceId, isDemo } }) => {
    const { journeyImport: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
    const [previewCommand, , clearPreviewCommand] = PreviewAutoBiographerJourney.use();
    const [importCommand, , clearImportCommand] = ImportAutoBiographerJourney.use();
    const inputId = useId();
    const { review, busy, done, error } = journey;

    if (isDemo) return <div role='alert'><Message severity='info' text={text.demo} live={false} /></div>;

    const target = { workspaceId, characterId };
    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        return journey.choose(file, target, drift, { command: previewCommand, clear: clearPreviewCommand }, text);
    };
    const confirm = () => journey.confirm(target, { command: importCommand, clear: clearImportCommand }, text);

    const preview = review?.preview;

    return (
        <div className='journey-import'>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <p className='journey-panel__line journey-panel__line--secondary'>
                {text.intro}
            </p>
            <div className='journey-import__file'>
                <label htmlFor={inputId}>{text.choose}</label>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </div>
            {busy && <p role='status' className='journey-panel__line'>{text.working}</p>}
            {done && <div role='alert'><Message severity='success' text={text.done} live={false} /></div>}
            {error && <Message severity='error' text={error} />}
            {review && preview && (
                <div className='journey-import'>
                    <h6 className='journey-panel__heading'>{format.fill(text.preview, { file: review.fileName, character: preview.characterName })}</h6>
                    {!preview.sameSourceCharacter && <Message severity='error' text={text.differentCharacter} />}
                    {preview.warnings.length > 0 && (
                        <div role='alert'>
                            <Message severity='warn' live={false}>
                                <ul className='journey-panel__list'>{preview.warnings.map(warning => <li key={warning}>{warning}</li>)}</ul>
                            </Message>
                        </div>
                    )}
                    <ul aria-label={text.momentsInFile} className='journey-panel__list'>
                        {preview.kinds.map(item => (
                            <li key={item.kind}>{format.fill(text.kindLine, { kind: kindKeys[item.kind] ? text[kindKeys[item.kind]] : text.kindOther, total: item.total, new: item.new })}</li>
                        ))}
                    </ul>
                    {preview.earliestAt && preview.latestAt && (
                        <p className='journey-panel__line'>{format.fill(text.range, { from: format.instant(preview.earliestAt), to: format.instant(preview.latestAt) })}</p>
                    )}
                    {preview.skipped.length > 0 && (
                        <p className='journey-panel__line journey-panel__line--secondary'>
                            {format.fill(text.skipped, { items: preview.skipped.map(item => format.fill(text.skippedItem, { label: item.label, count: item.count })).join(', ') })}
                        </p>
                    )}
                    <div>
                        <Button disabled={busy || preview.newCount === 0 || !preview.sameSourceCharacter} onClick={confirm}>
                            {preview.newCount === 0 ? text.nothingNew : format.fill(text.importNew, { count: preview.newCount })}
                        </Button>
                    </div>
                </div>
            )}
        </div>
    );
});
