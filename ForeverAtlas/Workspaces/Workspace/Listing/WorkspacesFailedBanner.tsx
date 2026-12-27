// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { ArcContext, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { workspacesText } from '../../workspacesText';
import { useSelectedWorkspace } from './useSelectedWorkspace';
import './WorkspaceSelector.css';

/** Without the workspace list every page looks as if nothing was imported, so say once that the read failed. */
export const WorkspacesFailedBanner = () => {
    const { selector: text } = useTranslation(workspacesText);
    const { isFailed } = useSelectedWorkspace();
    const { reconnectQueries } = useContext(ArcContext);
    if (!isFailed) return null;
    return <div className='workspaces-failed'>
        <Message severity='error'>{text.failed}</Message>
        {reconnectQueries && <Button type='button' variant='outline' onClick={() => reconnectQueries()}>{text.retry}</Button>}
    </div>;
};
