// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SpecializationForProfession } from '../../Specializations/Recording';
import { coverageText } from './coverageText';

/** Only mounted for reported profession cells; the existing read model is scoped to one character and profession. */
export const CoverageSpecialization = ({ workspaceId, characterId, professionKey }: { workspaceId: Guid; characterId: string; professionKey: string }) => {
    const text = useTranslation(coverageText);
    const format = useMessageFormat();
    const [result] = SpecializationForProfession.use({ workspaceId, characterId: Guid.parse(characterId), professionKey });
    if (!result.isReady) return null;
    const entry = result.data[0]?.entry;
    if (!result.isAuthorized || !result.isSuccess) {
        return <span className='professions-text--block professions-text--secondary'>{text.unavailableSpecialization}</span>;
    }
    return entry && (
        <span className='professions-text--block'>
            {format.fill(entry.trainerEvidence ? text.trainerSpecialization : text.specialization, { name: entry.name })}
        </span>
    );
};
