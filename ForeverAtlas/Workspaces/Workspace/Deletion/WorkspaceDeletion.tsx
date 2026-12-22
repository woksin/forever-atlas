// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { toast } from '@cratis/components/Notifications';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { clearFriendSplits } from '../../../Progression/Leveling/Splits/friendSplitsStorage';
import { workspacesText } from '../../workspacesText';
import { DeleteWorkspace } from './Deletion';
import { WorkspaceDeletionViewModel } from './WorkspaceDeletionViewModel';
import { rememberDeletedWorkspace, WorkspaceErasure } from '../Erasure/WorkspaceErasure';
import './WorkspaceDeletion.css';

interface Props { id: Guid; name: string }

export const WorkspaceDeletion = withViewModel<WorkspaceDeletionViewModel, Props>(WorkspaceDeletionViewModel, ({ viewModel: deletion, props: { id, name } }) => {
    const { deletion: text } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const [command] = DeleteWorkspace.use();
    const clearBrowserData = () => {
        const workspaceId = id.toString();
        rememberDeletedWorkspace(workspaceId);
        if (!clearFriendSplits(workspaceId)) toast.warn({ title: text.splitsCleanupFailed });
    };
    return (
        <div className='workspace-deletion'>
            <div role='alert'><Message severity='warn' text={format.fill(text.warning, { name })} live={false} /></div>
            <p>{text.erasure}</p>
            <LabeledTextInput label={text.confirmLabel} value={deletion.confirmation} onChange={value => deletion.confirm(value)} disabled={deletion.locked} />
            <Button variant='outline' tone='critical' disabled={!deletion.canDelete} onClick={() => void deletion.remove(command, id, clearBrowserData)}>{text.delete}</Button>
            {deletion.state === 'failed' && <Message severity='error' text={text.failed} />}
            {deletion.state === 'done' && <>
                <div role='alert'><Message severity='success' text={text.done} live={false} /></div>
                <WorkspaceErasure id={id.toString()} />
            </>}
        </div>
    );
});
