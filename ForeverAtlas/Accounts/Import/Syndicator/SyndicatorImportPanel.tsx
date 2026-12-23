// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { CharacterMappedImportViewModel } from '../CharacterMappedImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportFilePicker } from '../Upload/ImportFilePicker';
import { ImportNotice } from '../Upload/ImportNotice';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { formatCopper } from '../../../Design/format';
import { ImportSyndicatorInventory } from './Importing/Importing';
import { PreviewSyndicatorInventory, type SyndicatorInventoryPreview, type SyndicatorPreviewCharacter, type SyndicatorTarget } from './Previewing/Previewing';

type SourceText = Record<string, string>;
type Format = ReturnType<typeof useMessageFormat>;

const holdings = (character: SyndicatorPreviewCharacter, text: SourceText, format: Format) => [
    character.bagStacks != null && format.fill(text.bags, { count: character.bagStacks }),
    character.bankStacks != null && format.fill(text.bank, { count: character.bankStacks }),
    character.mailStacks != null && format.fill(text.mail, { count: character.mailStacks }),
    character.auctionListings != null && format.fill(text.auctions, { count: character.auctionListings }),
    character.money != null && formatCopper(Number(character.money), format.locale),
].filter(Boolean).join(' · ');

/** What the chosen character already knows, so the undated Syndicator section will not replace it. */
const kept = (character: SyndicatorPreviewCharacter, text: SourceText, target?: SyndicatorTarget) => !target ? '' : [
    character.bagStacks != null && target.bagsKnown && text.keptBags,
    character.bankStacks != null && target.bankKnown && text.keptBank,
    character.money != null && target.moneyKnown && text.keptMoney,
].filter(Boolean).join(', ');

const targetLabel = (target: SyndicatorTarget, text: SourceText, format: Format) =>
    format.fill(text.target, {
        name: target.name, level: target.level != null ? format.fill(text.levelPart, { level: target.level }) : '',
        class: target.class ? ` · ${target.class}` : '', region: target.region, ruleset: target.ruleset,
    });

/**
 * Syndicator inventory import. The importer confirms which workspace character each Syndicator character is;
 * a same-name suggestion is only pre-filled, never imported without the confirm step.
 */
export const SyndicatorImportPanel = withViewModel<CharacterMappedImportViewModel<SyndicatorInventoryPreview>, { workspaceId?: string }>(
    CharacterMappedImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const accounts = useTranslation(accountsText);
    const { shared, syndicator: text } = accounts;
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand] = PreviewSyndicatorInventory.use();
    const [importCommand] = ImportSyndicatorInventory.use();
    const messages = {
        tooLarge: format.fill(shared.tooLarge, { source: text.name, size: 16 }), previewFailed: format.fill(shared.previewFailed, { source: text.name }),
        notUtf8: shared.notUtf8, importFailed: format.fill(shared.importFailedRetry, { source: text.name }),
        inventoryFailed: format.fill(shared.inventoryFailed, { source: text.name }),
    };
    const { review, choices, busy, done, error, finding, chosen, duplicated } = viewModel;

    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, 'syndicator', { drift: driftCommand, preview: previewCommand }, messages);
    };

    const confirm = () => viewModel.confirm(workspaceId, importCommand, (syndicatorKey, characterId) => ({ syndicatorKey, characterId }), messages);

    const preview = review?.preview;

    return (
        <div className='import-form'>
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            <p className='import-form__text import-form__text--muted'>{text.intro}</p>
            <ImportFilePicker label={text.choose} accept='.lua' disabled={!workspaceId || busy} onChange={onFile} />
            {busy && !review && <p className='import-form__text import-form__text--muted'>{accounts.upload.reading}</p>}
            {error && <ImportNotice severity='error' text={error} />}
            {done && <ImportNotice severity='success' text={format.fill(shared.recorded, { source: text.name })} />}
            {preview && (
                <Surface className='import-form__panel'>
                    <h6 className='import-form__heading'>{format.fill(shared.format, { format: preview.format, version: preview.schemaVersion })}</h6>
                    {preview.warnings.map(warning => <ImportNotice key={warning} severity='warn' text={warning} />)}
                    {preview.characters.length === 0 && <p className='import-form__text import-form__text--muted'>{shared.noCharacters}</p>}
                    {preview.targets.length === 0 && <ImportNotice severity='info' text={shared.noTargets} />}
                    {preview.characters.map(character => {
                        const target = preview.targets.find(candidate => candidate.id.toString() === choices[character.key]);
                        const keptSections = kept(character, shared, target);
                        return (
                            <div key={character.key} className='import-form__item'>
                                <p className='import-form__text import-form__text--strong'>
                                    {character.name}{character.realmLabel ? ` · ${character.realmLabel}` : ''}{character.class ? ` · ${character.class}` : ''}
                                </p>
                                <p className='import-form__text import-form__text--muted import-form__text--small'>{holdings(character, shared, format)}</p>
                                <LabeledDropdown label={format.fill(shared.characterFor, { name: character.name })} value={choices[character.key] ?? ''} disabled={busy}
                                    onChange={value => viewModel.choose(character.key, value)} className='import-form__select' width='420px'
                                    options={[
                                        { value: '', label: shared.skip },
                                        ...preview.targets.map(candidate => ({ value: candidate.id.toString(), label: targetLabel(candidate, shared, format) })),
                                    ]} />
                                {keptSections && <p className='import-form__text import-form__text--muted import-form__text--small'>{format.fill(shared.kept, { sections: keptSections })}</p>}
                            </div>
                        );
                    })}
                    {preview.skipped.length > 0 && (
                        <p className='import-form__text import-form__text--muted import-form__text--small'>
                            {format.fill(shared.skipped, { items: preview.skipped.map(item => `${item.reason} (${item.count})`).join(', ') })}
                        </p>
                    )}
                    {duplicated && <ImportNotice severity='warn' text={shared.duplicated} />}
                    <div className='import-form__row'>
                        <Button variant='solid' onClick={confirm} disabled={busy || chosen.length === 0 || duplicated}>
                            {busy ? accounts.upload.importing : format.fill(shared.confirm, { count: chosen.length })}
                        </Button>
                        <Button variant='ghost' onClick={() => viewModel.cancel()} disabled={busy}>{accounts.upload.cancel}</Button>
                    </div>
                </Surface>
            )}
        </div>
    );
});
