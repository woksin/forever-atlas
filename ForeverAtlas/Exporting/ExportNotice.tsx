import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';
import { useId } from 'react';
import { TextArea } from '@cratis/components/Common';
import './ExportNotice.css';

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
        ? <span className='export-notice'>{text.private}</span> : null;
};

export const ShareableTextPreview = ({ value }: { value: string }) => {
    const text = useTranslation(exportText);
    const id = useId();
    return (
        <div className='export-preview'>
            <label htmlFor={id}>{text.preview}</label>
            <TextArea id={id} data-export-audience={ExportAudience.Shareable} value={value} readOnly rows={Math.min(6, value.split('\n').length)} />
        </div>
    );
};
