// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadRecommendations } from './downloadRecommendations';

export const RecommendationDownload = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => (
    <AddonExportForm workspaceId={workspaceId}
        title='Recommendation export'
        description={`Market: ${marketKey}. This file is for Connector; it does not update the game, and the current addon cannot display this format.`}
        downloadLabel='Download recommendations JSON'
        failureMessage='Could not download recommendations. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadRecommendations({ workspaceId: workspaceId.toString(), characterId, marketKey, characterKey }, signal)} />
);
