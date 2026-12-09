// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import type { RaidPrepAssignment } from '../RaidPrepBook';
import { raidPrepText } from '../raidPrepText';
import { AddRaidPrepToRestock } from './Restocking';
import { RaidPrepRestockViewModel } from './RaidPrepRestockViewModel';
import '../RaidPrep.css';

interface Props { workspaceId: Guid; assignment: RaidPrepAssignment }

export const RaidPrepRestock = withViewModel<RaidPrepRestockViewModel, Props>(RaidPrepRestockViewModel, ({ viewModel: restocking, props: { workspaceId, assignment } }) => {
    const { restock: text } = useTranslation(raidPrepText);
    const [command, setValues] = AddRaidPrepToRestock.use();
    const restock = `/inventory?workspace=${workspaceId}&tab=restock&character=${assignment.characterId}`;

    const add = () => {
        setValues({ workspaceId, assignmentId: assignment.id });
        return restocking.add(command, text.failure);
    };

    return (
        <div className='raid-prep-stack raid-prep-stack--small raid-prep-stack--start'>
            <p className='raid-prep-body raid-prep-muted'>{text.help}</p>
            <Button size='small' variant='outline' disabled={restocking.busy} onClick={add}>{text.add}</Button>
            {restocking.error && <Message severity='error' text={text.failure} />}
            {restocking.saved && <p className='raid-prep-body' role='status'>{text.saved} <AtlasLink to={restock}>{text.open}</AtlasLink></p>}
        </div>
    );
});
