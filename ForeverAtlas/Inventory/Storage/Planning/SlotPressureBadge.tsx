// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Tag } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SlotPressureForCharacter } from './Planning';
import { spacePlanText } from './spacePlanText';
import '../../inventory.css';

export const SlotPressureBadge = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const [result] = SlotPressureForCharacter.use({ workspaceId, characterId });
    const pressure = result.data[0];
    if (!result.isSuccess || !pressure) return null;
    return <Link className='inventory-tag-link' to={`/inventory/storage?character=${characterId}`}>
        <Tag severity='warn' value={format.fill(text.pressure, { free: pressure.free, total: pressure.total })} />
    </Link>;
};
