// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { todayText } from '../../todayText';
import { downloadRecommendations } from './downloadRecommendations';

export const RecommendationDownload = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const { exports: text } = useTranslation(todayText);
    const format = useMessageFormat();
    return (
        <AddonExportForm workspaceId={workspaceId}
            title={text.recommendationTitle}
            description={format.fill(text.recommendationDescription, { market: marketKey })}
            downloadLabel={text.recommendationDownload}
            failureMessage={text.recommendationFailure}
            download={(characterId, characterKey, signal) => downloadRecommendations({ workspaceId: workspaceId.toString(), characterId, marketKey, characterKey }, signal)} />
    );
};
