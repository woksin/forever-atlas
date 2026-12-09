// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AddonCompatibilityForWorkspace } from '../Addons/Report/Report';
import { CurrentVersions } from './Versions/Versions';
import { updatesText } from './updatesText';
import './Updates.css';

export const InstalledVersionDetails = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(updatesText);
    const format = useMessageFormat();
    const [local] = CurrentVersions.use();
    const [inventory] = AddonCompatibilityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const report = inventory.data.find(item => item.id.toString() === workspaceId);
    const addonVersion = report?.addons.find(addon => addon.folder.toLowerCase() === 'foreveratlas')?.version;
    const versions = local.isSuccess && local.isReady && local.hasData ? local.data : undefined;

    return <dl className='installed-versions'>
        <dt>{text.app}</dt>
        <dd>{versions?.app || text.unknown}</dd>
        <dt>{text.addon}</dt>
        <dd>
            <div>{addonVersion || text.unknown}</div>
            <p className='installed-versions__scanned'>{report && addonVersion
                ? format.fill(text.addonScanned, { time: format.instant(report.scannedAt) }) : text.addonUnknown}</p>
        </dd>
        <dt>{text.schema}</dt>
        <dd>{versions ? format.number(versions.schema) : text.unknown}</dd>
    </dl>;
};
