// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { formatCopper } from '../../../Design/format';
import { ImportSyndicatorInventory } from './Importing/Importing';
import { PreviewSyndicatorInventory, type SyndicatorInventoryPreview, type SyndicatorPreviewCharacter, type SyndicatorTarget } from './Previewing/Previewing';

type Review = { content: string; preview: SyndicatorInventoryPreview };

const holdings = (character: SyndicatorPreviewCharacter) => [
    character.bagStacks != null && `bags ${character.bagStacks}`,
    character.bankStacks != null && `bank ${character.bankStacks}`,
    character.mailStacks != null && `mail ${character.mailStacks}`,
    character.auctionListings != null && `auctions ${character.auctionListings}`,
    character.money != null && formatCopper(Number(character.money)),
].filter(Boolean).join(' · ');

/** What the chosen character already knows, so the undated Syndicator section will not replace it. */
const kept = (character: SyndicatorPreviewCharacter, target?: SyndicatorTarget) => !target ? '' : [
    character.bagStacks != null && target.bagsKnown && 'bags',
    character.bankStacks != null && target.bankKnown && 'bank',
    character.money != null && target.moneyKnown && 'money',
].filter(Boolean).join(', ');

const targetLabel = (target: SyndicatorTarget) =>
    `${target.name}${target.level != null ? ` · ${target.level}` : ''}${target.class ? ` · ${target.class}` : ''} · ${target.region} / ${target.ruleset}`;

/**
 * Syndicator inventory import. The importer confirms which workspace character each Syndicator character is;
 * a same-name suggestion is only pre-filled, never imported without the confirm step.
 */
export const SyndicatorImport = ({ workspaceId }: { workspaceId?: string }) => {
    const [previewCommand] = PreviewSyndicatorInventory.use();
    const [importCommand] = ImportSyndicatorInventory.use();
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
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose a Syndicator file no larger than 16 MiB.');
            return;
        }

        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'The Syndicator file could not be previewed.');
                return;
            }
            const preview = outcome.response as SyndicatorInventoryPreview;
            setChoices(Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()])));
            setReview({ content, preview });
        } catch {
            setError('The file could not be read as UTF-8 Lua.');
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
            importCommand.choices = chosen.map(([syndicatorKey, target]) => ({ syndicatorKey, characterId: Guid.parse(target) }));
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setDone(true);
                setReview(undefined);
            } else {
                setError(outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') ||
                    'The Syndicator inventory could not be imported. Choose the file again for an updated preview.');
            }
        } catch {
            setError('The Syndicator inventory could not be imported.');
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>
                Adds bags, bank, mail, own auctions and money from Syndicator.lua (WTF/Account/&lt;account&gt;/SavedVariables) to characters this
                workspace already has. You choose which character each one is. Syndicator does not record when it saw a container, so it only
                fills containers nothing is known about; a dated observation from the Forever Atlas addon or Alts Forever always wins.
            </Typography>
            <Button variant='outlined' component='label' disabled={!workspaceId || busy} sx={{ alignSelf: 'flex-start' }}>
                Choose Syndicator.lua
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {busy && !review && <Typography color='text.secondary'>Reading preview…</Typography>}
            {error && <Alert severity='error'>{error}</Alert>}
            {done && <Alert severity='success'>Syndicator inventory recorded.</Alert>}
            {preview && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>Detected format: {preview.format} ({preview.schemaVersion})</Typography>
                    {preview.warnings.map(warning => <Alert key={warning} severity='warning'>{warning}</Alert>)}
                    {preview.characters.length === 0 && <Typography color='text.secondary'>This file has no characters with inventory.</Typography>}
                    {preview.targets.length === 0 && <Alert severity='info'>This workspace has no characters yet. Import the Forever Atlas addon or Alts Forever first.</Alert>}
                    {preview.characters.map(character => {
                        const target = preview.targets.find(candidate => candidate.id.toString() === choices[character.key]);
                        const keptSections = kept(character, target);
                        return (
                            <Box key={character.key} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                <Typography sx={{ fontWeight: 700 }}>
                                    {character.name}{character.realmLabel ? ` · ${character.realmLabel}` : ''}{character.class ? ` · ${character.class}` : ''}
                                </Typography>
                                <Typography variant='body2' color='text.secondary'>{holdings(character)}</Typography>
                                <TextField select size='small' label={`Forever Atlas character for ${character.name}`} value={choices[character.key] ?? ''} disabled={busy}
                                    onChange={event => setChoices(current => ({ ...current, [character.key]: event.target.value }))} sx={{ maxWidth: 420 }}>
                                    <MenuItem value=''>Do not import</MenuItem>
                                    {preview.targets.map(candidate => <MenuItem key={candidate.id.toString()} value={candidate.id.toString()}>{targetLabel(candidate)}</MenuItem>)}
                                </TextField>
                                {keptSections && <Typography variant='body2' color='text.secondary'>Already known and kept: {keptSections}.</Typography>}
                            </Box>
                        );
                    })}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            Skipped: {preview.skipped.map(item => `${item.reason} (${item.count})`).join(', ')}.
                        </Typography>
                    )}
                    {duplicated && <Alert severity='warning'>Each Forever Atlas character can be chosen once.</Alert>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={busy || chosen.length === 0 || duplicated}>
                            {busy ? 'Importing…' : `Confirm import for ${chosen.length} character(s)`}
                        </Button>
                        <Button onClick={() => setReview(undefined)} disabled={busy}>Cancel</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
