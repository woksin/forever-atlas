import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';
import { TextField, Typography } from '@mui/material';

// Browser counterpart of ExportAudienceAttribute. These markers describe the intended destination, not source rights.
export enum ExportAudience {
    Private = 'private',
    Shareable = 'shareable',
}

const exportText = defineTranslations('en', {
    private: 'Private export. Contains personal data. Keep it for your own use.',
    preview: 'Preview of what will be shared',
}, {
    nb: {
        private: 'Privat eksport. Inneholder personopplysninger. Behold den til eget bruk.',
        preview: 'Forhåndsvisning av det som deles',
    },
});

export const ExportNotice = ({ audience }: { audience: ExportAudience }) => {
    const text = useTranslation(exportText);
    return audience === ExportAudience.Private
        ? <Typography variant='caption' color='text.secondary'>{text.private}</Typography> : null;
};

export const ShareableTextPreview = ({ value }: { value: string }) => {
    const text = useTranslation(exportText);
    return <TextField data-export-audience={ExportAudience.Shareable} label={text.preview} value={value} fullWidth multiline maxRows={6} size='small'
        slotProps={{ input: { readOnly: true } }} />;
};
