// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { retentionText } from '../Storage/Pruning/retentionText';
import { MarketRetentionForInstallation, SetMarketRetention } from '../Storage/Retention/Retention';
import { type SettingChangeGroup, settingReadStatus } from './settingChanges';

export const useRetentionChanges = (): SettingChangeGroup => {
    const text = useTranslation(retentionText);
    const [query] = MarketRetentionForInstallation.use();
    const [command] = SetMarketRetention.use();
    const status = settingReadStatus(query);
    return {
        id: 'retention', scope: 'installation', status,
        rows: status === 'ready' && query.data.some(retention => !!retention.sources?.length) ? [{
            id: 'retention', name: text.settings, path: '/settings/storage#retention',
            reset: () => {
                command.useDefault = true;
                command.sources = [];
                return command.execute();
            },
        }] : [],
    };
};
