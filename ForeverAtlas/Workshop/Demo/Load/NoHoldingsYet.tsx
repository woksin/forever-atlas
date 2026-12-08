// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Surface } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { LoadWorkshopDemoButton } from './LoadWorkshopDemoButton';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import '../../workshop.css';

/** Empty state shared by Inventory, Professions and Workshop: nothing observed yet in this workspace. */
export const NoHoldingsYet = ({ what }: { what: string }) => {
    const { select } = useSelectedWorkspace();
    const { demo: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const reasons: Record<string, string> = {
        'is nothing to compare against owned stock': text.whatNothingToCompare,
        'are no professions': text.whatNoProfessions,
        'are no holdings': text.whatNoHoldings,
    };
    return (
        <Surface as='div' className='workshop-surface workshop-surface--roomy workshop-stack'>
            <p className='workshop-text'>{format.fill(text.noHoldings, { what: reasons[what] ?? what })}</p>
            <div className='workshop-form workshop-form--start'>
                <LoadWorkshopDemoButton onLoaded={select} />
                <AtlasLinkButton variant='ghost' to='/settings'>{text.import}</AtlasLinkButton>
            </div>
        </Surface>
    );
};
