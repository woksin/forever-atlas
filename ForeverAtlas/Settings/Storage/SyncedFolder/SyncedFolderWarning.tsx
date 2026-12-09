import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { CheckSyncedFolder } from './SyncedFolder';
import { syncedFolderText } from './syncedFolderText';
import './SyncedFolderWarning.css';

export const SyncedFolderWarning = () => {
    const [result] = CheckSyncedFolder.use();
    const [dismissed, setDismissed] = useState(false);
    const text = useTranslation(syncedFolderText);
    if (!result.data?.detected || dismissed) return null;

    return <div role='alert' className='synced-folder-warning atlas-no-print'>
        <Message severity='warn' live={false}>
            {text.warning}{' '}<AtlasLink to='/settings#workspace-data'>{text.open}</AtlasLink>
        </Message>
        <Button variant='ghost' size='small' onClick={() => setDismissed(true)} label={text.dismiss} />
    </div>;
};
