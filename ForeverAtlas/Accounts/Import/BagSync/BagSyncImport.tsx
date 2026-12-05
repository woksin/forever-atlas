// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../ImportDriftNotices';
import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { formatCopper } from '../../../Design/format';
import { ImportBagSyncInventory } from './Importing/Importing';
import { PreviewBagSyncInventory, type BagSyncInventoryPreview, type BagSyncPreviewCharacter, type BagSyncTarget } from './Previewing/Previewing';

type Review = { content: string; preview: BagSyncInventoryPreview };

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
    character.money != null && formatCopper(Number(character.money)),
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
export const BagSyncImport = ({ workspaceId }: { workspaceId?: string }) => {
    const accounts = useTranslation(accountsText);
    const { shared, bagSync: text } = accounts;
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
    const [previewCommand] = PreviewBagSyncInventory.use();
    const [importCommand] = ImportBagSyncInventory.use();
    const [review, setReview] = useState<Review>();
    const [choices, setChoices] = useState<Record<string, string>>({});
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || !workspaceId || busy) return;
        setReview(undefined);
        setDone(false);
        setError(undefined);
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(format.fill(shared.tooLarge, { source: text.name, size: 16 }));
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'bagsync', [content])) return;
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || format.fill(shared.previewFailed, { source: text.name }));
                return;
            }
            const preview = outcome.response as BagSyncInventoryPreview;
            setChoices(Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()])));
            setReview({ content, preview });
        } catch {
            setError(shared.notUtf8);
        } finally {
            setBusy(false);
        }
    };

    const chosen = Object.entries(choices).filter(([, target]) => target);
    const duplicated = new Set(chosen.map(([, target]) => target)).size !== chosen.length;

    const confirm = async () => {
        if (!review || !workspaceId || busy || chosen.length === 0 || duplicated) return;
        setBusy(true);
        setError(undefined);
        try {
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.content = review.content;
            importCommand.choices = chosen.map(([bagSyncKey, target]) => ({ bagSyncKey, characterId: Guid.parse(target) }));
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setDone(true);
                setReview(undefined);
            } else {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') ||
                    format.fill(shared.importFailedRetry, { source: text.name }));
            }
        } catch {
            setError(format.fill(shared.inventoryFailed, { source: text.name }));
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                {text.choose}
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>{accounts.upload.reading}</Typography>}
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>{format.fill(shared.recorded, { source: text.name })}</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>{format.fill(shared.format, { format: preview.format, version: preview.schemaVersion })}</Typography>
                    {preview.warnings.map(warning => <Alert key={warning} severity='warning'>{warning}</Alert>)}
                    {preview.characters.length === 0 && <Typography color='text.secondary'>{shared.noCharacters}</Typography>}
                    {preview.targets.length === 0 && <Alert severity='info'>{shared.noTargets}</Alert>}
                    {preview.characters.map(character => {
                        const target = preview.targets.find(candidate => candidate.id.toString() === choices[character.key]);
                        const keptSections = kept(character, shared, target);
                        return (
                            <Box key={character.key} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                <Typography sx={{ fontWeight: 700 }}>
                                    {character.name}{character.realmLabel ? ` · ${character.realmLabel}` : ''}{character.class ? ` · ${character.class}` : ''}
                                </Typography>
                                <Typography variant='body2' color='text.secondary'>{holdings(character, shared, format)}</Typography>
                                <TextField select size='small' label={format.fill(shared.characterFor, { name: character.name })} value={choices[character.key] ?? ''} disabled={busy}
                                    onChange={event => setChoices(current => ({ ...current, [character.key]: event.target.value }))} sx={{ maxWidth: 420 }}>
                                    <MenuItem value=''>{shared.skip}</MenuItem>
                                    {preview.targets.map(candidate => <MenuItem key={candidate.id.toString()} value={candidate.id.toString()}>{targetLabel(candidate, shared, format)}</MenuItem>)}
                                </TextField>
                                {keptSections && <Typography variant='body2' color='text.secondary'>{format.fill(shared.kept, { sections: keptSections })}</Typography>}
                            </Box>
                        );
                    })}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            {format.fill(shared.skipped, { items: preview.skipped.map(item => `${item.reason} (${item.count})`).join(', ') })}
                        </Typography>
                    )}
                    {duplicated && <Alert severity='warning'>{shared.duplicated}</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={busy || chosen.length === 0 || duplicated}>
                            {busy ? accounts.upload.importing : format.fill(shared.confirm, { count: chosen.length })}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>{accounts.upload.cancel}</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
