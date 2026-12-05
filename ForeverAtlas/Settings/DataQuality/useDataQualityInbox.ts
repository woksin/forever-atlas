// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { IdentityReviewForWorkspace } from '../../Characters/Identity/Review/Review';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AllSourceHealth } from '../../Market/Sources/Health/Health';
import { AddonCompatibilityForWorkspace } from '../Addons/Report/Report';
import { settingsText } from '../settingsText';
import type { DataQualityState } from './DataQualityContext';
import { dataQualityText } from './dataQualityText';
import { QualityEvidenceForWorkspace } from './Observing/Observing';
import { olderAdapterFiles } from './olderAdapterFiles';
import { catalogIssues, coverageIssues, fileIssues, identityIssues, mappingIssues, skippedIssues } from './qualityIssues';

const useCoverageClock = (enabled: boolean) => {
    const [now, setNow] = useState(() => new Date());
    useEffect(() => {
        if (!enabled) return;
        const timer = window.setInterval(() => setNow(new Date()), 60_000);
        return () => window.clearInterval(timer);
    }, [enabled]);
    return now;
};

const isAvailable = (result: QueryResultWithState<unknown>) => result.isSuccess && result.isAuthorized;
const availableRows = <T>(result: QueryResultWithState<T[]>): T[] => isAvailable(result) ? result.data : [];

export const useDataQualityInbox = (): DataQualityState => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const workspaceId = selected?.isDemo ? undefined : selected?.id;
    const args = workspaceId ? { workspaceId } : undefined;
    const [roster] = CharactersInWorkspace.when(!!args).use(args);
    const [evidence] = QualityEvidenceForWorkspace.when(!!args).use(args);
    const [addons] = AddonCompatibilityForWorkspace.when(!!args).use(args);
    const [sources] = AllSourceHealth.when(!!args).use();
    const [identity] = IdentityReviewForWorkspace.when(!!args).use(args);
    const text = useTranslation(dataQualityText);
    const { coverage } = useTranslation(settingsText);
    const { fill, dateTime } = useMessageFormat();
    const now = useCoverageClock(!!args);
    const results = [roster, evidence, addons, sources, identity];
    if (isLoading) return { issues: [], state: 'loading' };
    if (isFailed) return { issues: [], state: 'unavailable' };
    if (!workspaceId) return { issues: [], state: selected?.isDemo ? 'demo' : 'noWorkspace' };
    if (results.some(result => result.isPerforming && !result.hasData)) return { issues: [], state: 'loading' };
    const state = results.every(isAvailable) ? 'ready' : 'unavailable';
    const characterEvidence = availableRows(evidence);
    const files = olderAdapterFiles(availableRows(addons)[0]);
    const format = { text, fill, dateTime };
    const issues = [
        ...mappingIssues(availableRows(roster), format),
        ...identityIssues(isAvailable(identity) ? identity.data : undefined, format),
        ...characterEvidence.flatMap(character => coverageIssues(character, coverage, format, now)),
        ...characterEvidence.flatMap(character => catalogIssues(character, format)),
        ...fileIssues(files, format),
        ...skippedIssues(availableRows(sources), format),
    ];
    return { state, issues: issues.map(issue => ({ ...issue, path: workspacePath(issue.path, workspaceId) })) };
};

const workspacePath = (path: string, workspaceId: Guid): string => {
    const [route, hash] = path.split('#');
    return `${route}${route.includes('?') ? '&' : '?'}workspace=${encodeURIComponent(workspaceId.toString())}${hash ? `#${hash}` : ''}`;
};
