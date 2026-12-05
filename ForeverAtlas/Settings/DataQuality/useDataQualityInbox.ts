// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';
import type { DataQualityState } from './DataQualityContext';
import { dataQualityText } from './dataQualityText';
import { DataQualityForWorkspace } from './Observing/Inbox';
import { SharedMarketGaps } from './Observing/SharedMarketGaps';
import { useAdapterDriftLabels } from '../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { useClientChangeLabels } from '../../Accounts/Import/ClientChanges/ClientChangeNotices';
import { catalogIssues, coverageIssues, fileIssues, identityIssues, mappingIssues, skippedIssues } from './qualityIssues';

const isAvailable = (result: { isSuccess: boolean; isAuthorized: boolean }) => result.isSuccess && result.isAuthorized;

export const useDataQualityInbox = (): DataQualityState => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const workspaceId = selected?.isDemo ? undefined : selected?.id;
    const args = workspaceId ? { workspaceId } : undefined;
    const [inbox] = DataQualityForWorkspace.when(!!args).use(args);
    const [market] = SharedMarketGaps.when(!!args).use();
    const text = useTranslation(dataQualityText);
    const { coverage } = useTranslation(settingsText);
    const { fill, dateTime, locale } = useMessageFormat();
    const ageLimits = useEvidenceAgeLimits();
    const drift = useAdapterDriftLabels();
    const clientChangeLabel = useClientChangeLabels();
    if (isLoading) return { issues: [], state: 'loading' };
    if (isFailed) return { issues: [], state: 'unavailable' };
    if (!workspaceId) return { issues: [], state: selected?.isDemo ? 'demo' : 'noWorkspace' };
    if ([inbox, market].some(result => result.isPerforming && !result.hasData)) return { issues: [], state: 'loading' };
    const data = isAvailable(inbox) ? inbox.data : undefined;
    const evidence = data?.clientChanges;
    const clientChanges = evidence?.workspaceId?.toString() === workspaceId.toString() ? evidence : undefined;
    const state = data?.mapping && data.identity && data.coverage && data.catalog && data.adapterFiles && data.adapterDrift && clientChanges && isAvailable(market)
        ? 'ready' : 'unavailable';
    const format = { text, fill, dateTime };
    const clientNotices = (clientChanges?.notices ?? []).map(notice => ({
        id: `clientChange:${notice.characterId}`,
        ...clientChangeLabel(notice),
    }));
    const issues = [
        ...mappingIssues(data?.mapping ?? [], format),
        ...identityIssues(data?.identity ?? [], format),
        ...coverageIssues(data?.coverage ?? [], coverage, format, locale, ageLimits),
        ...catalogIssues(data?.catalog ?? [], format),
        ...fileIssues(data?.adapterFiles ?? [], format),
        ...(data?.adapterDrift ?? []).map(finding => ({
            id: `adapterDrift:${finding.adapterId}`,
            title: drift.heading(finding),
            description: [...drift.differences(finding), drift.history(finding), drift.kept].join(' · '),
            action: drift.open,
            path: '/settings#addons',
        })),
        ...clientNotices,
        ...skippedIssues(isAvailable(market) ? market.data : [], format),
    ];
    return {
        state,
        issues: issues.map(issue => ({ ...issue, path: workspacePath(issue.path, workspaceId) })),
        clientChanges: clientChanges && { workspaceId: clientChanges.workspaceId.toString(), notices: clientNotices },
    };
};

const workspacePath = (path: string, workspaceId: Guid): string => {
    const [route, hash] = path.split('#');
    return `${route}${route.includes('?') ? '&' : '?'}workspace=${encodeURIComponent(workspaceId.toString())}${hash ? `#${hash}` : ''}`;
};
