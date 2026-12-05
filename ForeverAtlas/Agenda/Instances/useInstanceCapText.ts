// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatRange } from '../../Design/evidence';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { instanceCapText } from './instanceCapText';
import type { InstanceHourlyCap } from './Tracking/Tracking';

export type CapEstimate = NonNullable<InstanceHourlyCap['estimate']>;

type CapText = ReturnType<typeof instanceCapText.forLocale>;
type Format = ReturnType<typeof useMessageFormat>;

const sourceLabels = (text: CapText) => new Map(Object.entries({
    'nova-instance-tracker': text.novaLog,
    'alts-forever': text.altsLog,
    altstable: text.stableLog,
    'forever-atlas-addon': text.atlasLog,
    manual: text.manualLog,
    imported: text.importedLog,
}));

const slotRange = (text: CapText, format: Format, estimate?: CapEstimate | null) => {
    if (!estimate) return text.unknown;
    const { earliestSlotAt, latestSlotAt, evaluatedAt } = estimate;
    if (!earliestSlotAt || !latestSlotAt) return text.unknown;
    const label = (at: Date | string) => new Date(at).getTime() <= new Date(evaluatedAt).getTime() ? text.now : format.dateTime(at);
    return formatRange(label(earliestSlotAt), label(latestSlotAt), format.locale);
};

const scenarioText = (text: CapText, format: Format, scenario: CapEstimate['scenarios'][number]) => {
    const { source: name, sourceUrl, entriesPerHour, entriesPerDay } = scenario;
    const reported = name === 'Nova Instance Tracker fan-site description' ? text.novaSource : name;
    const label = sourceUrl ? format.fill(text.defaultSource, { source: reported }) : text.playerSettings;
    const hour = entriesPerHour != null ? format.fill(text.hourly, { count: entriesPerHour }) : undefined;
    const day = entriesPerDay != null ? format.fill(text.daily, { count: entriesPerDay }) : sourceUrl ? text.notReported : undefined;
    return { label, limits: [hour, day].filter(Boolean).join(' · ') };
};

export const useInstanceCapText = () => {
    const text = useTranslation(instanceCapText);
    const format = useMessageFormat();
    const sources = sourceLabels(text);
    const source = (id: string) => sources.get(id) ?? id;
    return {
        text, source,
        range: (estimate?: CapEstimate | null) => format.fill(text.nextSlot, { range: slotRange(text, format, estimate) }),
        title: (id?: string | null) => id ? format.fill(text.withLog, { title: text.checkTitle, source: source(id) }) : text.checkTitle,
        counts: (estimate: CapEstimate) => format.fill(text.counts, { hour: estimate.entriesInLastHour, day: estimate.entriesInLastDay }),
        scenario: (scenario: CapEstimate['scenarios'][number]) => scenarioText(text, format, scenario),
    };
};
