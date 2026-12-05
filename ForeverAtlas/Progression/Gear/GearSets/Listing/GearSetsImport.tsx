// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { ImportGearSets } from '../Importing/Importing';
import { PreviewGearSets } from '../Previewing/Previewing';
import { gearSetAddons } from './gearSetLabels';

/** The parts of the preview response this screen shows. */
interface Preview {
    characterName: unknown;
    source: unknown;
    sets: { name: string; itemSlots: number; emptySlots: number }[];
    replacedCount: number;
    skipped: { label: string; count: number }[];
}

type Review = { fileName: string; content: string; preview: Preview };

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string) => {
    if (!outcome.isAuthorized) return 'You are not authorized to import gear sets in this workspace.';
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const GearSetsImport = ({ workspaceId, characterId, isDemo }: { workspaceId: Guid; characterId: Guid; isDemo: boolean }) => {
    const [previewCommand, , clearPreviewCommand] = PreviewGearSets.use();
    const [importCommand, , clearImportCommand] = ImportGearSets.use();
    const [review, setReview] = useState<Review>();
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();
    const inputId = useId();
    const mounted = useRef(false);

    useLayoutEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    if (isDemo) return <Alert severity='info'>Gear sets cannot be imported into a demo character.</Alert>;

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setDone(false);
        setError(undefined);
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose an ItemRack or Outfitter file no larger than 16 MiB.');
            return;
        }

        let failure = 'The file could not be read as UTF-8 Lua.';
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (!mounted.current) return;
            failure = 'The gear set preview could not be loaded.';
            previewCommand.workspaceId = workspaceId;
            previewCommand.characterId = characterId;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(commandFailure(outcome, failure));
                return;
            }
            setReview({ fileName: file.name, content, preview: outcome.response as Preview });
        } catch {
            setError(failure);
        } finally {
            clearPreviewCommand();
            setBusy(false);
        }
    };

    const confirm = async () => {
        if (!review || busy) return;
        const failure = 'The gear sets could not be imported. Choose the file again for an updated preview before retrying.';
        setBusy(true);
        setError(undefined);
        try {
            importCommand.workspaceId = workspaceId;
            importCommand.characterId = characterId;
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setDone(true);
                setReview(undefined);
            } else {
                setError(commandFailure(outcome, failure));
            }
        } catch {
            setError(failure);
        } finally {
            clearImportCommand();
            setBusy(false);
        }
    };

    const preview = review?.preview;
    const addon = preview ? gearSetAddons[Number(preview.source)] ?? 'the addon' : '';

    return (
        <Box sx={{ display: 'grid', gap: 1 }}>
            <Typography component='h3' variant='subtitle1'>Import gear sets</Typography>
            <Typography variant='body2' color='text.secondary'>
                Choose this character&rsquo;s own ItemRack.lua or Outfitter.lua (WTF/Account/&lt;account&gt;/&lt;realm&gt;/&lt;character&gt;/SavedVariables).
                The file does not name the character, so the sets are stored for this one. Previewing does not import anything.
                Importing replaces this character&rsquo;s sets from the same addon. Outfitter outfits stored in the game&rsquo;s equipment manager are skipped.
            </Typography>
            <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                <Typography component='label' htmlFor={inputId}>Choose ItemRack.lua or Outfitter.lua</Typography>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </Box>
            {busy && <Typography role='status'>Working…</Typography>}
            {done && <Alert severity='success'>Gear sets imported.</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && preview && (
                <Box sx={{ display: 'grid', gap: 1 }}>
                    <Typography variant='subtitle2'>Preview: {review.fileName} ({addon}) for {String(preview.characterName)}</Typography>
                    {preview.sets.length === 0
                        ? <Alert severity='warning'>No gear sets were found in this file.</Alert>
                        : (
                            <Box component='ul' aria-label='Gear sets in this file' sx={{ m: 0, pl: 2 }}>
                                {preview.sets.map((set, index) => (
                                    <li key={`${set.name}-${index}`}>{set.name}: {set.itemSlots} items{set.emptySlots > 0 ? `, ${set.emptySlots} slots left empty` : ''}</li>
                                ))}
                            </Box>
                        )}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            Skipped: {preview.skipped.map(item => `${item.label} (${item.count})`).join(', ')}.
                        </Typography>
                    )}
                    <Box>
                        <Button variant='contained' disabled={busy || (preview.sets.length === 0 && preview.replacedCount === 0)} onClick={confirm}>
                            {`Import ${preview.sets.length} sets from ${addon}${preview.replacedCount > 0 ? `, replacing ${preview.replacedCount}` : ''}`}
                        </Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
