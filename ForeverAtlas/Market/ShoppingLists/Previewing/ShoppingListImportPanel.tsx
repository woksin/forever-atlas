import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import type { MarketOption } from '../../MarketOption';
import { PreviewShoppingLists, type ShoppingListPreview } from './Previewing';
import { ShoppingListReview } from './ShoppingListReview';
import { shoppingListsText } from './shoppingListsText';

const maxFileBytes = 16 * 1024 * 1024;
const maxExportBytes = 256 * 1024;

export const ShoppingListImportPanel = ({ workspaceId, markets }: { workspaceId: Guid; markets: readonly MarketOption[] }) => {
    const text = useTranslation(shoppingListsText);
    const title = useId();
    const [pasted, setPasted] = useState('');
    const [preview, setPreview] = useState<ShoppingListPreview>();
    const [command] = PreviewShoppingLists.use();
    const runner = useCommandRunner(text.readFailed);

    const previewInput = async (input: File | string) => {
        setPreview(undefined);
        await runner.run(async () => {
            const fromFile = typeof input !== 'string';
            if (fromFile ? input.size > maxFileBytes : new TextEncoder().encode(input).length > maxExportBytes)
                return { isSuccess: false };
            command.workspaceId = workspaceId;
            command.savedVariables = fromFile;
            command.content = fromFile ? new TextDecoder('utf-8', { fatal: true }).decode(await input.arrayBuffer()) : input;
            try {
                const result = await command.execute();
                if (result.isSuccess && result.response) {
                    setPreview(result.response);
                    return { isSuccess: true };
                }
                return { isSuccess: false };
            } finally {
                command.content = '';
            }
        });
    };

    return <Paper component='section' aria-labelledby={title} variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={2}>
            <Typography id={title} component='h2' variant='h6'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.help}</Typography>
            <TextField fullWidth multiline minRows={2} maxRows={6} label={text.paste} value={pasted} disabled={runner.busy}
                onChange={event => { setPreview(undefined); setPasted(event.target.value.slice(0, maxExportBytes + 1)); }} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                <Button variant='outlined' disabled={runner.busy || !pasted.trim()} onClick={() => void previewInput(pasted)}>{text.preview}</Button>
                <Button variant='outlined' component='label' disabled={runner.busy}>
                    {text.chooseFile}
                    <input type='file' accept='.lua' hidden disabled={runner.busy} onChange={event => {
                        const file = event.currentTarget.files?.[0];
                        event.currentTarget.value = '';
                        if (file) void previewInput(file);
                    }} />
                </Button>
            </Stack>
            {!!runner.errors.length && <Alert severity='error'>{text.readFailed}</Alert>}
            {preview && <ShoppingListReview workspaceId={workspaceId} markets={markets} lists={preview.lists} />}
        </Stack>
    </Paper>;
};
