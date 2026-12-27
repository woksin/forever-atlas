// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { CharacterMappedImportViewModel } from '../CharacterMappedImportViewModel';
import { ImportDriftNotices } from '../ImportDriftNotices';
import type { ChangeEvent } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { formatCopper } from '../../../Design/format';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { ImportBagSyncInventory } from './Importing/Importing';
import { PreviewBagSyncInventory, type BagSyncInventoryPreview, type BagSyncPreviewCharacter, type BagSyncTarget } from './Previewing/Previewing';
import './BagSyncImport.css';
import '../../../Agenda/agenda.css';

type SourceText = Record<string, string>;
type Format = ReturnType<typeof useMessageFormat>;

const holdings = (character: BagSyncPreviewCharacter, text: SourceText, format: Format) => [
    character.bagStacks != null && format.fill(text.bags, { count: character.bagStacks }),
    character.bankStacks != null && format.fill(text.bank, { count: character.bankStacks }),
    character.mailStacks != null && format.fill(text.mail, { count: character.mailStacks }),
    character.auctionListings != null && (character.auctionsScannedAt
        ? format.fill(text.auctionsScanned, { count: character.auctionListings, date: new Date(character.auctionsScannedAt).toLocaleDateString(format.locale) })
        : format.fill(text.auctions, { count: character.auctionListings })),
    character.currencies != null && format.fill(text.currencies, { count: character.currencies }),
    character.money != null && formatCopper(Number(character.money), format.locale),
].filter(Boolean).join(' · ');

/** What the chosen character already knows, so the undated BagSync section will not replace it. */
const kept = (character: BagSyncPreviewCharacter, text: SourceText, target?: BagSyncTarget) => !target ? '' : [
    character.bagStacks != null && target.bagsKnown && text.keptBags,
    character.bankStacks != null && target.bankKnown && text.keptBank,
    character.money != null && target.moneyKnown && text.keptMoney,
].filter(Boolean).join(', ');

const targetLabel = (target: BagSyncTarget, text: SourceText, format: Format) =>
    format.fill(text.target, {
        name: target.name, level: target.level != null ? format.fill(text.levelPart, { level: target.level }) : '',
        class: target.class ? ` · ${target.class}` : '', region: target.region, ruleset: target.ruleset,
    });

/**
 * BagSync inventory import. The importer confirms which workspace character each BagSync character is;
 * a same-name suggestion is only pre-filled, never imported without the confirm step.
 */
export const BagSyncImportPanel = withViewModel<CharacterMappedImportViewModel<BagSyncInventoryPreview>, { workspaceId?: string }>(
    CharacterMappedImportViewModel, ({ viewModel, props: { workspaceId } }) => {
    const accounts = useTranslation(accountsText);
    const { shared, bagSync: text } = accounts;
    const format = useMessageFormat();
    const [driftCommand] = CheckAdapterLayout.use();
    const [previewCommand] = PreviewBagSyncInventory.use();
    const [importCommand] = ImportBagSyncInventory.use();
    const messages = {
        tooLarge: format.fill(shared.tooLarge, { source: text.name, size: 16 }), previewFailed: format.fill(shared.previewFailed, { source: text.name }),
        notUtf8: shared.notUtf8, importFailed: format.fill(shared.importFailedRetry, { source: text.name }),
        inventoryFailed: format.fill(shared.inventoryFailed, { source: text.name }),
    };
    const { review, choices, busy, done, error, finding, chosen, duplicated } = viewModel;

    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        void viewModel.load(file, workspaceId, 'bagsync', { drift: driftCommand, preview: previewCommand }, messages);
    };

    const confirm = () => viewModel.confirm(workspaceId, importCommand, (bagSyncKey, characterId) => ({ bagSyncKey, characterId }), messages);

    const preview = review?.preview;

    return (
        <div className='bagsync-import'>
            <ImportDriftNotices finding={finding} workspaceId={workspaceId} />
            <p className='bagsync-import__muted'>{text.intro}</p>
            <label className='bagsync-import__file' aria-disabled={!workspaceId || busy || undefined}>
                <span>{text.choose}</span>
                <input className='bagsync-import__file-input' type='file' accept='.lua' disabled={!workspaceId || busy} onChange={onFile} />
            </label>
            {busy && !review && <p className='bagsync-import__muted'>{accounts.upload.reading}</p>}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
            {done && <div role='alert'><Message severity='success' text={format.fill(shared.recorded, { source: text.name })} live={false} /></div>}
            {preview && (
                <Surface as='section' className='bagsync-import__review agenda-panel'>
                    <h3 className='bagsync-import__heading'>{format.fill(shared.format, { format: preview.format, version: preview.schemaVersion })}</h3>
                    {preview.warnings.map(warning => <div key={warning} role='alert'><Message severity='warn' text={warning} live={false} /></div>)}
                    {preview.characters.length === 0 && <p className='bagsync-import__muted'>{shared.noCharacters}</p>}
                    {preview.targets.length === 0 && <div role='alert'><Message severity='info' text={shared.noTargets} live={false} /></div>}
                    {preview.characters.map(character => {
                        const target = preview.targets.find(candidate => candidate.id.toString() === choices[character.key]);
                        const keptSections = kept(character, shared, target);
                        return (
                            <div key={character.key} className='bagsync-import__character'>
                                <p className='bagsync-import__name'>
                                    {character.name}{character.realmLabel ? ` · ${character.realmLabel}` : ''}{character.class ? ` · ${character.class}` : ''}
                                </p>
                                <p className='bagsync-import__detail'>{holdings(character, shared, format)}</p>
                                <LabeledDropdown label={format.fill(shared.characterFor, { name: character.name })}
                                    value={choices[character.key] ?? ''} disabled={busy} width='min(100%, 420px)'
                                    onChange={next => viewModel.choose(character.key, next)}
                                    options={[
                                        { value: '', label: shared.skip },
                                        ...preview.targets.map(candidate => ({ value: candidate.id.toString(), label: targetLabel(candidate, shared, format) })),
                                    ]} />
                                {keptSections && <p className='bagsync-import__detail'>{format.fill(shared.kept, { sections: keptSections })}</p>}
                            </div>
                        );
                    })}
                    {preview.skipped.length > 0 && (
                        <p className='bagsync-import__detail'>
                            {format.fill(shared.skipped, { items: preview.skipped.map(item => `${item.reason} (${item.count})`).join(', ') })}
                        </p>
                    )}
                    {duplicated && <div role='alert'><Message severity='warn' text={shared.duplicated} live={false} /></div>}
                    <div className='bagsync-import__actions'>
                        <Button onClick={confirm} disabled={busy || chosen.length === 0 || duplicated}>
                            {busy ? accounts.upload.importing : format.fill(shared.confirm, { count: chosen.length })}
                        </Button>
                        <Button variant='ghost' onClick={() => viewModel.cancel()} disabled={busy}>{accounts.upload.cancel}</Button>
                    </div>
                </Surface>
            )}
        </div>
    );
});
