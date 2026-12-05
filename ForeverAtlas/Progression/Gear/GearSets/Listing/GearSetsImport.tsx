// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { Alert, Box, Button, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { ImportGearSets } from '../Importing/Importing';
import { PreviewGearSets } from '../Previewing/Previewing';
import { gearSetAddons } from './gearSetLabels';
import { gearText, GearText } from '../../gearText';

/** The parts of the preview response this screen shows. */
interface Preview {
    characterName: unknown;
    source: unknown;
    sets: { name: string; itemSlots: number; emptySlots: number }[];
    replacedCount: number;
    skipped: { label: string; count: number }[];
}

type Review = { fileName: string; content: string; preview: Preview };

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string, text: GearText['import']) => {
    if (!outcome.isAuthorized) return text.unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const GearSetsImport = ({ workspaceId, characterId, isDemo }: { workspaceId: Guid; characterId: Guid; isDemo: boolean }) => {
    const { import: text } = useTranslation(gearText);
    const drift = useAdapterDriftCheck();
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

    if (isDemo) return <Alert severity='info'>{text.demo}</Alert>;

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setDone(false);
        setError(undefined);
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(text.tooLarge);
            return;
        }

        let failure = text.readFailed;
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'gear', [content], file.name)) return;
            if (!mounted.current) return;
            failure = text.previewFailed;
            previewCommand.workspaceId = workspaceId;
            previewCommand.characterId = characterId;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(commandFailure(outcome, failure, text));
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
        const failure = text.importFailed;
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
                setError(commandFailure(outcome, failure, text));
            }
        } catch {
            setError(failure);
        } finally {
            clearImportCommand();
            setBusy(false);
        }
    };

    const preview = review?.preview;
    const addon = preview ? gearSetAddons[Number(preview.source)] ?? text.theAddon : '';

    return (
        <Box sx={{ display: 'grid', gap: 1 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography component='h3' variant='subtitle1'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>
                {text.intro}
            </Typography>
            <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                <Typography component='label' htmlFor={inputId}>{text.choose}</Typography>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </Box>
            {busy && <Typography role='status'>{text.working}</Typography>}
            {done && <Alert severity='success'>{text.done}</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && preview && (
                <Box sx={{ display: 'grid', gap: 1 }}>
                    <Typography variant='subtitle2'>{fillTemplate(text.preview, { file: review.fileName, addon, character: String(preview.characterName) })}</Typography>
                    {preview.sets.length === 0
                        ? <Alert severity='warning'>{text.noSets}</Alert>
                        : (
                            <Box component='ul' aria-label={text.setsInFile} sx={{ m: 0, pl: 2 }}>
                                {preview.sets.map((set, index) => (
                                    <li key={`${set.name}-${index}`}>{fillTemplate(text.setLine, { name: set.name, items: set.itemSlots, empty: set.emptySlots > 0 ? fillTemplate(text.setEmpty, { count: set.emptySlots }) : '' })}</li>
                                ))}
                            </Box>
                        )}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            {fillTemplate(text.skipped, { list: preview.skipped.map(item => fillTemplate(text.skippedItem, { label: item.label, count: item.count })).join(', ') })}
                        </Typography>
                    )}
                    <Box>
                        <Button variant='contained' disabled={busy || (preview.sets.length === 0 && preview.replacedCount === 0)} onClick={confirm}>
                            {fillTemplate(text.confirm, { count: preview.sets.length, addon, replacing: preview.replacedCount > 0 ? fillTemplate(text.replacing, { count: preview.replacedCount }) : '' })}
                        </Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
