// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AdapterDriftNotice, useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ClientChangeNotices } from '../ClientChanges/ClientChangeNotices';
import { ChangeEvent, useRef, useState } from 'react';
import { Alert, Box, Button, Chip, Paper, TextField, Typography } from '@mui/material';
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
import { ImportPreview, PreviewSavedVariables } from './Upload';
import { PreviewPortableExport } from '../Portable/Portable';
import { AccountExport } from '../AccountExport';
import { registerCollectionExportFields } from '../CollectionObservations';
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
import { withinPortableJsonLimits } from '../Portable/withinPortableJsonLimits';

registerAddonCostExportField();
registerTalentsExportField();
registerCollectionExportFields();
registerItemInfoExportField();
registerSpecSnapshotExportField();
registerBatch8ExportFields();
registerBatch9ExportFields();
registerItemSetProgressExportField();

type Phase = 'idle' | 'previewing' | 'previewed' | 'importing' | 'done' | 'failed';
type ImportSource = 'atlas' | 'alts' | 'portable' | 'auto';
const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const portableExports = (text: string): AccountExport[] | null => {
    const parsed = JSON.parse(text);
    if (!withinPortableJsonLimits(parsed)) return null;
    if (parsed?.isDemo === true) throw new Error('Demo exports are not imported as real observations.');
    const wrapped = Array.isArray(parsed?.accountExports);
    if (wrapped && parsed.schemaVersion !== 1 && parsed.schemaVersion !== 2) throw new Error('Invalid portable account export.');
    const snapshots: AccountExport[] = wrapped ? parsed.accountExports : [parsed];
    if (snapshots.length < 1 || snapshots.length > 64 || snapshots.some(snapshot => snapshot?.schemaVersion !== 1)) {
        throw new Error('Invalid portable account export.');
    }
    return snapshots;
};

export const UploadImport = ({ workspaceId, source = 'auto' }: { workspaceId?: string; source?: ImportSource }) => {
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
    const drift = useAdapterDriftCheck();
    const [preview] = PreviewSavedVariables.use();
    const [previewPortable] = PreviewPortableExport.use();
    const [importExport] = ImportAccountExport.use();
    const playersMetSource = useRef<string | undefined>(undefined);
    const [phase, setPhase] = useState<Phase>('idle');
    const [result, setResult] = useState<ImportPreview>();
    const [remaining, setRemaining] = useState<AccountExport[]>([]);
    const [message, setMessage] = useState<string>();
    const [accountToken, setAccountToken] = useState('');
    const itemCount = result && 'items' in result.export && Array.isArray(result.export.items) ? result.export.items.length : 0;
    const isPortable = source === 'portable';
    const busy = phase === 'previewing' || phase === 'importing';

    const fail = (reason: string) => { setMessage(reason); setPhase('failed'); };

    const reviewNext = async (exports: AccountExport[], id: Guid) => {
        previewPortable.workspaceId = id;
        previewPortable.export = exports[0];
        const outcome = await previewPortable.execute();
        if (!outcome.isSuccess || !outcome.response) {
            fail(text.previewFailed);
            return;
        }
        setRemaining(exports.slice(1));
        setResult(outcome.response as ImportPreview);
        setPhase('previewed');
    };

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (!file || !workspaceId) return;
        drift.clear();
        playersMetSource.current = undefined;
        if (file.size > 16 * 1024 * 1024) {
            fail(text.tooLarge);
            return;
        }
        setPhase('previewing');
        setMessage(undefined);
        setRemaining([]);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            const id = Guid.parse(workspaceId);
            if (isPortable) {
                const exports = portableExports(content);
                if (!exports) {
                    fail(text.portableLimit);
                    return;
                }
                await reviewNext(exports, id);
                return;
            }
            if (await drift.refuses(id, source === 'atlas' ? 'forever-atlas-addon' : source === 'alts' ? 'alts-forever' : 'account', [content], file.name)) {
                setResult(undefined);
                setPhase('failed');
                return;
            }
            preview.content = content;
            preview.workspaceId = id;
            preview.accountToken = Guid.parse(uuid.test(accountToken) ? accountToken : '00000000-0000-0000-0000-000000000000');
            const outcome = await preview.execute();
            if (outcome.isSuccess && outcome.response) {
                playersMetSource.current = content.includes('ForeverAtlasPlayersMet') ? content : undefined;
                setResult(outcome.response as ImportPreview);
                setPhase('previewed');
            } else {
                fail(outcome.isValid ? text.fileNotPreviewed : text.invalidFile);
            }
        } catch {
            fail(isPortable ? text.unreadablePortable : text.unreadable);
        }
    };

    const confirm = async () => {
        if (!result || !workspaceId) return;
        setPhase('importing');
        try {
            const id = Guid.parse(workspaceId);
            importExport.export = result.export;
            importExport.workspaceId = id;
            const outcome = await importExport.execute();
            if (!outcome.isSuccess) {
                fail(text.importFailed);
                return;
            }
            if (playersMetSource.current) {
                const history = await fetch(`/api/workspaces/${encodeURIComponent(workspaceId)}/players-met/import`, {
                    method: 'POST', redirect: 'error', cache: 'no-store',
                    headers: { 'Content-Type': 'application/octet-stream', 'X-Atlas-Players-Met': 'import' },
                    body: new TextEncoder().encode(playersMetSource.current),
                });
                if (!history.ok && ![403, 404, 405].includes(history.status)) {
                    fail(text.importFailed);
                    return;
                }
            }
            if (remaining.length) await reviewNext(remaining, id);
            else setPhase('done');
        } catch {
            fail(text.importFailed);
        } finally {
            playersMetSource.current = undefined;
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <ClientChangeNotices workspaceId={workspaceId} />
            <AdapterDriftNotice finding={drift.finding} />
            {(source === 'auto' || source === 'alts') && (
                <Box sx={{ display: 'flex', gap: 1, alignItems: 'start', flexWrap: 'wrap' }}>
                    <TextField label={source === 'alts' ? text.altsToken : text.thirdPartyToken} value={accountToken} onChange={e => setAccountToken(e.target.value.trim())}
                        disabled={busy} error={accountToken.length > 0 && !uuid.test(accountToken)} size='small'
                        helperText={source === 'alts'
                            ? text.altsTokenHelp
                            : text.thirdPartyTokenHelp} />
                    <Button disabled={busy} onClick={() => setAccountToken(crypto.randomUUID())}>{text.generateToken}</Button>
                </Box>
            )}
            <Button variant='outlined' component='label' disabled={!workspaceId || busy || (source === 'alts' && !uuid.test(accountToken))} sx={{ alignSelf: 'flex-start' }}>
                {isPortable ? text.chooseJson : source === 'atlas' ? text.chooseAtlas : source === 'alts' ? text.chooseAlts : text.chooseLua}
                <input type='file' accept={isPortable ? '.json' : '.lua'} hidden onChange={onFile} />
            </Button>
            {!workspaceId && <Typography color='text.secondary'>{text.waiting}</Typography>}
            {phase === 'previewing' && <Typography color='text.secondary'>{text.reading}</Typography>}
            {phase === 'failed' && <Alert severity='error'>{message}</Alert>}
            {phase === 'done' && <Alert severity='success'>{text.recorded}</Alert>}
            {phase === 'done' && !isPortable && workspaceId && result && (
                <>
                    <ImportDiffPanel key={result.export.batchId} workspaceId={workspaceId} batchKey={result.export.batchId} warnings={result.warnings} />
                    <Typography variant='subtitle1' component='h2'>{text.assignRuleset}</Typography>
                    <CharacterMapping key={workspaceId} workspace={Guid.parse(workspaceId)} />
                </>
            )}
            {(phase === 'previewed' || phase === 'importing') && result && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>{format.fill(text.format, { format: result.format })}</Typography>
                    {remaining.length > 0 && <Typography color='text.secondary'>{format.fill(text.moreSnapshots, { count: remaining.length })}</Typography>}
                    {result.alreadyImported && <Alert severity='info'>{text.alreadyImported}</Alert>}
                    {result.warnings.map(w => <Alert key={w} severity='warning'>{w}</Alert>)}
                    {itemCount > 0 && <Typography color='text.secondary'>{format.fill(text.itemObservations, { count: itemCount })}</Typography>}
                    {!!result.export.lootLog?.windows.length && <Typography variant='body2' color='text.secondary'>
                        {format.fill(text.lootWindows, { count: result.export.lootLog.windows.length.toLocaleString(format.locale) })}
                    </Typography>}
                    {result.characters.length === 0 && itemCount === 0 && <Typography color='text.secondary'>{text.noCharacters}</Typography>}
                    {result.characters.map((c, index) => (
                        <Box key={result.export.characters[index]?.sourceCharacterKey ?? index}>
                            <Typography sx={{ fontWeight: 700 }}>{c.name} {c.level != null && format.fill(text.level, { level: c.level })} {!c.isKnown && <Chip size='small' label={text.isNew} sx={{ ml: 1 }} />}</Typography>
                            <Typography variant='body2' color='text.secondary'>{format.fill(text.observed, { time: format.dateTime(c.observedAt) })}</Typography>
                            {c.hasNameConflict && <Alert severity='warning'>{text.nameConflict}</Alert>}
                            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 0.5 }}>
                                {c.sections.map(s => <Box key={s.name} sx={{ display: 'flex', gap: 0.5, alignItems: 'center' }}><Typography variant='body2'>{sectionTitles.get(s.name) ?? s.name}</Typography><CompletenessChip completeness={s.completeness} /></Box>)}
                            </Box>
                        </Box>
                    ))}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={phase === 'importing'}>{phase === 'importing' ? text.importing : text.confirm}</Button>
                        <Button onClick={() => { setPhase('idle'); setResult(undefined); }} disabled={phase === 'importing'}>{text.cancel}</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
