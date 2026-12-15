// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tooltip } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { dataQualityText } from '../Settings/DataQuality/dataQualityText';
import type { CharacterCaveatKind } from '../Settings/DataQuality/DataQualityContext';
import { useDataQuality } from '../Settings/DataQuality/DataQualityContext';
import { characterCaveats } from '../Settings/DataQuality/rowCaveats';
import { useStateIcon } from './StateIcon';

/** Short label for a data-quality flag that affects one row, with the reason in a tooltip. */
export const CaveatChip = ({ label, why }: { label: string; why: string }) => {
    const icon = useStateIcon('attention');
    return (
        <Tooltip content={why}>
            <span role='note' aria-label={`${label}: ${why}`}>
                <Tag icon={icon} severity='warn' value={label} />
            </span>
        </Tooltip>
    );
};

/** The caveats the data-quality inbox raises for one character, as chips for that character's row. */
export const CharacterCaveats = ({ characterId }: { characterId: string }) => {
    const { issues } = useDataQuality();
    const { caveat } = useTranslation(dataQualityText);
    const why: Record<CharacterCaveatKind, string> = {
        unmapped: caveat.unmappedWhy,
        missingSection: caveat.missingSectionWhy,
        staleSection: caveat.staleSectionWhy,
        unknownIds: caveat.unknownIdsWhy,
    };
    const label: Record<CharacterCaveatKind, string> = {
        unmapped: caveat.unmapped,
        missingSection: caveat.missingSection,
        staleSection: caveat.staleSection,
        unknownIds: caveat.unknownIds,
    };
    return <>{characterCaveats(issues, characterId).map(kind => <CaveatChip key={kind} label={label[kind]} why={why[kind]} />)}</>;
};
