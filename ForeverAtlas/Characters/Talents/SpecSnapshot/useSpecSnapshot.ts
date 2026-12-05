// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { ExportedSpecSnapshot } from '../../../Accounts/Import/SpecSnapshotExportFields';
import { assessEvidenceAge, evidenceAgeMarkers } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SpecSnapshotForCharacter } from './SpecSnapshotQuery';
import { specSnapshotText } from './specSnapshotText';

const dayMs = 86_400_000;

const describeReading = (snapshot: ExportedSpecSnapshot, now: Date, format: ReturnType<typeof useMessageFormat>,
    text: ReturnType<typeof specSnapshotText.forLocale>) => {
    const days = Math.floor((now.getTime() - new Date(snapshot.observedAt).getTime()) / dayMs);
    const readingAge = days >= 0 && Number.isFinite(days)
        ? format.fill(text.readingAge, { age: new Intl.RelativeTimeFormat(format.locale, { numeric: 'always' }).format(-days, 'day') })
        : text.unknownAge;
    const points = snapshot.pointsByTree.map(tree => tree.points == null ? text.unknown : format.number(tree.points)).join('/');
    return format.fill(text.reading, { name: snapshot.name ?? text.unknown, points: points || text.unknown, readingAge });
};

export const useSpecSnapshot = (workspaceId: Guid, characterId: Guid, now = new Date()) => {
    const text = useTranslation(specSnapshotText);
    const format = useMessageFormat();
    const [result] = SpecSnapshotForCharacter.use({ workspaceId, characterId });
    const limits = useEvidenceAgeLimits();
    const title = text.title;
    if (!result.hasData && result.isPerforming) return { title, line: text.loading };
    if (!result.isAuthorized || !result.isSuccess) return { title, line: text.unavailable };
    const snapshot = result.data?.find(row => row.workspaceId.toString() === workspaceId.toString() &&
        row.id.toString() === characterId.toString())?.snapshot;
    if (!snapshot) return { title, line: text.unknownSnapshot };
    const age = assessEvidenceAge(snapshot.observedAt, 'characterSection', limits, now);
    return { title, line: [describeReading(snapshot, now, format, text), ...evidenceAgeMarkers(age, format.locale)].join(' · ') };
};
