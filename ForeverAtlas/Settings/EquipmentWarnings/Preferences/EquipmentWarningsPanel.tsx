// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { defaultRepairThreshold } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspaceSettingsText } from '../../workspaceSettingsText';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { EquipmentWarningsPanelViewModel } from './EquipmentWarningsPanelViewModel';
import { EquipmentWarningsInWorkspace, SetEquipmentWarnings } from './Preferences';
import './EquipmentWarningsPanel.css';

export const EquipmentWarningsPanel = withViewModel<EquipmentWarningsPanelViewModel, { workspaceId: Guid }>(EquipmentWarningsPanelViewModel, ({ viewModel: panel, props: { workspaceId } }) => {
    const { equipment: text } = useTranslation(workspaceSettingsText);
    const format = useMessageFormat();
    const [query] = EquipmentWarningsInWorkspace.use({ workspaceId });
    const [command] = SetEquipmentWarnings.use();
    const stored = query.data[0];
    useEffect(() => panel.load(stored), [panel, stored]);

    return <QueryState {...query} hasData={query.hasData} isEmpty={false}>
        <form className='equipment-warnings' onSubmit={event => {
            event.preventDefault();
            void panel.save(command, workspaceId, text.saveFailed);
        }}>
            <p className='equipment-warnings__intro'>{text.intro}</p>
            <LabeledTextInput label={text.repair} value={panel.repair} onChange={repair => panel.setRepair(repair)} invalid={panel.threshold === undefined}
                help={format.fill(text.repairHelp, { default: defaultRepairThreshold })} inputMode='numeric' maxLength={3} />
            <LabeledTextInput label={text.enchants} value={panel.slots} onChange={slots => panel.setSlots(slots)} invalid={panel.enchants === undefined}
                help={text.enchantsHelp} maxLength={128} />
            <div className='equipment-warnings__actions'>
                <Button type='submit' variant='outline' disabled={panel.busy || !panel.isValid} label={text.save} />
            </div>
            {panel.error && <Message severity='error' text={panel.error} />}
        </form>
    </QueryState>;
});
