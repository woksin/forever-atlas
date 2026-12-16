// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { withViewModel } from '@cratis/arc.react.mvvm';
import { AdapterDriftNotice } from '../AdapterDrift/AdapterDriftNotice';
import { CheckAdapterLayout } from '../AdapterDrift/Checking/Checking';
import { UploadImportViewModel, uuid, type ImportSource } from './UploadImportViewModel';
import { ClientChangeNotices } from '../ClientChanges/ClientChangeNotices';
import type { ChangeEvent } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { ImportFilePicker } from './ImportFilePicker';
import { ImportNotice } from './ImportNotice';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { CharacterMapping } from '../../../Onboarding/Setup/Mapping/CharacterMapping';
import { outgoingMailText } from '../../../Inventory/OutgoingMail/outgoingMailText';
import { pvpText } from '../../../Progression/Pvp/pvpText';
import { preparationText } from '../../../Characters/Preparation/preparationText';
import { itemSetText } from '../../../Progression/Gear/ItemSets/Listing/itemSetText';
import { playReceiptsText } from '../../../Agenda/PlaySessions/Listing/playReceiptsText';
import { registerItemSetProgressExportField } from '../ItemSetProgressExportField';
import { weaponSkillsText } from '../../../Characters/WeaponSkills/Tracking/weaponSkillsText';
import { specSnapshotText } from '../../../Characters/Talents/SpecSnapshot/specSnapshotText';
import { PreviewSavedVariables } from './Upload';
import { PreviewPortableExport } from '../Portable/Portable';
import { collectionProgressText } from '../../../Collections/Tracking/Progress/collectionProgressText';
import { ImportDiffPanel } from '../Diff/ImportDiffPanel';
import { registerAddonCostExportField } from '../AddonCost/AddonCostExportFields';
import { addonCostText } from '../../../Settings/Coverage/addonCostText';
import { repeatablesText } from '../../../Agenda/Repeatables/repeatablesText';
import { registerTalentsExportField } from '../TalentsExportFields';
import { registerItemInfoExportField } from '../ItemInfoExportFields';
import { registerBatch8ExportFields } from '../Batch8ExportFields';
import { registerBatch9ExportFields } from '../Batch9ExportFields';
import { registerSpecSnapshotExportField } from '../SpecSnapshotExportFields';
import { ImportAccountExport } from '../Importing/Importing';
import { CompletenessChip } from '../../../Design/CompletenessChip';

registerAddonCostExportField();
registerTalentsExportField();
registerItemInfoExportField();
registerSpecSnapshotExportField();
registerBatch8ExportFields();
registerBatch9ExportFields();
registerItemSetProgressExportField();

export const UploadImport = withViewModel<UploadImportViewModel, { workspaceId?: string; source?: ImportSource }>(
    UploadImportViewModel, ({ viewModel, props: { workspaceId, source = 'auto' } }) => {
    const { upload: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const outgoingMail = useTranslation(outgoingMailText);
    const pvp = useTranslation(pvpText);
    const spec = useTranslation(specSnapshotText);
    const itemSets = useTranslation(itemSetText);
    const playReceipts = useTranslation(playReceiptsText);
    const weaponSkills = useTranslation(weaponSkillsText);
    const preparation = useTranslation(preparationText);
    const cost = useTranslation(addonCostText);
    const repeatables = useTranslation(repeatablesText);
    const { kinds } = useTranslation(collectionProgressText);
    const sectionTitles = new Map([
        ['companions', kinds.companions],
        ['titles', kinds.titles],
        ['toys', kinds.toys],
        ['addonCost', cost.heading],
        ['outgoingMail', outgoingMail.title],
        ['auctionMail', text.auctionMail],
        ['xpGains', text.xpGains],
        ['deaths', text.deaths],
        ['pvpProgress', pvp.preview],
        ['specSnapshot', spec.preview],
        ['weaponSkillLines', weaponSkills.title],
        ['itemSetProgress', itemSets.preview],
        ['playSessions', playReceipts.title],
        ['activeBuffs', preparation.active],
        ['repeatableQuests', repeatables.title],
        ['personalWorldBuffs', preparation.history],
    ]);
    const [driftCommand] = CheckAdapterLayout.use();
    const [preview] = PreviewSavedVariables.use();
    const [previewPortable] = PreviewPortableExport.use();
    const [importExport] = ImportAccountExport.use();
    const { phase, result, remaining, message, accountToken, finding, busy, itemCount, skippedQuickNotes } = viewModel;
    const isPortable = source === 'portable';
    const messages = {
        previewFailed: text.previewFailed, tooLarge: text.tooLarge, portableLimit: text.portableLimit, fileNotPreviewed: text.fileNotPreviewed,
        invalidFile: text.invalidFile, unreadable: text.unreadable, unreadablePortable: text.unreadablePortable, importFailed: text.importFailed,
    };
    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        void viewModel.load(file, workspaceId, source, { drift: driftCommand, preview, portable: previewPortable }, messages);
    };
    const confirm = () => viewModel.confirm(workspaceId, { import: importExport, portable: previewPortable }, messages);
    return (
        <div className='import-form'>
            <ClientChangeNotices workspaceId={workspaceId} />
            <AdapterDriftNotice finding={finding} />
            {(source === 'auto' || source === 'alts') && (
                <div className='import-form__row import-form__row--start'>
                    <LabeledTextInput label={source === 'alts' ? text.altsToken : text.thirdPartyToken} value={accountToken} onChange={(next: string) => viewModel.setToken(next)}
                        disabled={busy} invalid={accountToken.length > 0 && !uuid.test(accountToken)}
                        help={source === 'alts'
                            ? text.altsTokenHelp
                            : text.thirdPartyTokenHelp} />
                    <Button variant='ghost' disabled={busy} onClick={() => viewModel.setToken(crypto.randomUUID())}>{text.generateToken}</Button>
                </div>
            )}
            <ImportFilePicker label={isPortable ? text.chooseJson : source === 'atlas' ? text.chooseAtlas : source === 'alts' ? text.chooseAlts : text.chooseLua}
                accept={isPortable ? '.json' : '.lua'} disabled={!workspaceId || busy || (source === 'alts' && !uuid.test(accountToken))} onChange={onFile} />
            {!workspaceId && <p className='import-form__text import-form__text--muted'>{text.waiting}</p>}
            {phase === 'previewing' && <p className='import-form__text import-form__text--muted'>{text.reading}</p>}
            {phase === 'failed' && message && <ImportNotice severity='error' text={message} />}
            {phase === 'done' && <ImportNotice severity='success' text={text.recorded} />}
            {phase === 'done' && skippedQuickNotes > 0 && <ImportNotice severity='warn' text={format.fill(text.skippedQuickNotes, { count: skippedQuickNotes })} />}
            {phase === 'done' && !isPortable && workspaceId && result && (
                <>
                    <ImportDiffPanel key={result.export.batchId} workspaceId={workspaceId} batchKey={result.export.batchId} warnings={result.warnings} />
                    <h2 className='import-form__heading'>{text.assignRuleset}</h2>
                    <CharacterMapping key={workspaceId} workspace={Guid.parse(workspaceId)} />
                </>
            )}
            {(phase === 'previewed' || phase === 'importing') && result && (
                <Surface className='import-form__panel'>
                    <h6 className='import-form__heading'>{format.fill(text.format, { format: result.format })}</h6>
                    {remaining.length > 0 && <p className='import-form__text import-form__text--muted'>{format.fill(text.moreSnapshots, { count: remaining.length })}</p>}
                    {result.alreadyImported && <ImportNotice severity='info' text={text.alreadyImported} />}
                    {result.warnings.map(w => <ImportNotice key={w} severity='warn' text={w} />)}
                    {itemCount > 0 && <p className='import-form__text import-form__text--muted'>{format.fill(text.itemObservations, { count: itemCount })}</p>}
                    {!!result.export.lootLog?.windows.length && <p className='import-form__text import-form__text--muted import-form__text--small'>
                        {format.fill(text.lootWindows, { count: result.export.lootLog.windows.length.toLocaleString(format.locale) })}
                    </p>}
                    {result.characters.length === 0 && itemCount === 0 && <p className='import-form__text import-form__text--muted'>{text.noCharacters}</p>}
                    {result.characters.map((c, index) => (
                        <div key={result.export.characters[index]?.sourceCharacterKey ?? index} className='import-form__item'>
                            <p className='import-form__text import-form__text--strong import-form__inline'>{c.name} {c.level != null && format.fill(text.level, { level: c.level })} {!c.isKnown && <Tag severity='info' value={text.isNew} />}</p>
                            <p className='import-form__text import-form__text--muted import-form__text--small'>{format.fill(text.observed, { time: format.dateTime(c.observedAt) })}</p>
                            {c.hasNameConflict && <ImportNotice severity='warn' text={text.nameConflict} />}
                            <div className='import-form__row'>
                                {c.sections.map(s => <div key={s.name} className='import-form__inline'><span className='import-form__text--small'>{sectionTitles.get(s.name) ?? s.name}</span><CompletenessChip completeness={s.completeness} /></div>)}
                            </div>
                        </div>
                    ))}
                    <div className='import-form__row'>
                        <Button variant='solid' onClick={confirm} disabled={phase === 'importing'}>{phase === 'importing' ? text.importing : text.confirm}</Button>
                        <Button variant='ghost' onClick={() => viewModel.cancel()} disabled={phase === 'importing'}>{text.cancel}</Button>
                    </div>
                </Surface>
            )}
        </div>
    );
});
