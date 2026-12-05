import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Link } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { CheckSyncedFolder } from './SyncedFolder';
import { syncedFolderText } from './syncedFolderText';

export const SyncedFolderWarning = () => {
    const [result] = CheckSyncedFolder.use();
    const [dismissed, setDismissed] = useState(false);
    const text = useTranslation(syncedFolderText);
    if (!result.data?.detected || dismissed) return null;

    return <Alert severity='warning' onClose={() => setDismissed(true)} closeText={text.dismiss} className='atlas-no-print' sx={{ mb: 2 }}>
        {text.warning}{' '}<Link component={RouterLink} to='/settings#workspace-data'>{text.open}</Link>
    </Alert>;
};
