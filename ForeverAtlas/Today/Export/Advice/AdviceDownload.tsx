// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { formatRange } from '../../../Design/evidence';
import { type Advice, type Activity } from '../../Advice/Current/adviceTypes';
import { labelOf, todayText } from '../../todayText';
import './AdviceDownload.css';

// The downloaded files are documents, not UI: their wording stays English whatever language the app shows.
const { kind: kindLabels, eligibility: eligibilityLabels, hiddenReason: hiddenLabels } = todayText.forLocale('en');

const text = (value: string): string => value.replace(/\s+/g, ' ').replace(/[\\`*_{}[\]()#+.!|<>~&-]/g, '\\$&');
const at = (value?: Date | string): string => value ? new Date(value).toISOString() : 'time unknown';

type CapEstimate = NonNullable<Activity['instanceCap']>;

const scenarioLine = ({ source, sourceUrl, entriesPerHour, entriesPerDay }: CapEstimate['scenarios'][number]) => {
    const hour = entriesPerHour == null ? undefined : `${entriesPerHour}/hour`;
    const day = entriesPerDay != null ? `${entriesPerDay}/24 hours` : sourceUrl ? 'daily limit not reported' : undefined;
    const label = sourceUrl ? `[${text(source)}](${sourceUrl}) (reported default)` : text(source);
    return `- ${label}: ${[hour, day].filter(Boolean).join(' · ')}`;
};

const slotRange = ({ earliestSlotAt, latestSlotAt, evaluatedAt }: CapEstimate) => {
    if (!earliestSlotAt || !latestSlotAt) return 'unknown without a recent dated log';
    const iso = (value: Date | string) => new Date(value) <= new Date(evaluatedAt) ? 'now' : at(value);
    return formatRange(iso(earliestSlotAt), iso(latestSlotAt), 'en');
};

const instanceCapLines = (activity: Activity): string[] => {
    if (activity.kind !== 'instance-cap') return [];
    const cap = activity.instanceCap;
    if (!cap) return ['Estimated next slot (unverified): unknown without a recent dated log'];
    return [
        `Estimated next slot (unverified): ${slotRange(cap)}`,
        `Recorded: ${cap.entriesInLastHour} in the past hour · ${cap.entriesInLastDay} in the past 24 hours`,
        ...cap.scenarios.map(scenarioLine),
    ];
};

const plainGold = (gold: Activity['gold']) => gold == null ? gold : { ...gold, basis: gold.basis.text };

const plainAdvice = (advice: Advice) => ({
    ...advice,
    statedDefaults: advice.statedDefaults.map(note => note.text),
    heroComparison: advice.heroComparison.map(note => note.text),
    activities: advice.activities.map(({ whyParts: _whyParts, ...activity }) => ({
        ...activity,
        title: activity.title.text,
        why: activity.why.text,
        gold: plainGold(activity.gold),
        goldUnknownReason: activity.goldUnknownReason == null ? activity.goldUnknownReason : activity.goldUnknownReason.text,
        riskReason: activity.riskReason.text,
        prerequisites: activity.prerequisites.map(row => ({
            ...row,
            label: row.label.text,
            resolution: row.resolution == null ? row.resolution : row.resolution.text,
        })),
        evidence: activity.evidence.map(row => ({ ...row, detail: row.detail.text })),
        assumptions: activity.assumptions.map(note => note.text),
    })),
    plan: {
        ...advice.plan,
        verifyFirst: advice.plan.verifyFirst.map(note => note.text),
        notes: advice.plan.notes.map(note => note.text),
        steps: advice.plan.steps.map(step => ({
            ...step,
            title: step.title.text,
            gold: plainGold(step.gold),
            fallbackTitle: step.fallbackTitle == null ? step.fallbackTitle : step.fallbackTitle.text,
        })),
    },
    hidden: advice.hidden.map(row => ({ ...row, title: row.title.text })),
});

const actionLines = (activity: Activity): string[] => [
    `### ${activity.rank}. ${text(activity.title.text)}`,
    '',
    `${text(labelOf(kindLabels, activity.kind))} · ${text(labelOf(eligibilityLabels, activity.eligibility))}`
        + ` · ${text(activity.confidence)} · ${activity.minutes} min · score ${activity.score}${activity.hasStaleInputs ? ' · stale inputs' : ''}`,
    ...(activity.characterName ? [`Character: ${text(activity.characterName)}`] : []),
    ...(activity.deadline ? [`Deadline: ${at(activity.deadline)}`] : []),
    ...(activity.link ? [`In-app location: ${text(activity.link)}`] : []),
    '',
    `${text(activity.reasonCode)}: ${text(activity.why.text)}`,
    ...instanceCapLines(activity),
    activity.gold
        ? `Gold (low / middle / high): ${activity.gold.lowCopper} / ${activity.gold.midCopper} / ${activity.gold.highCopper} copper. ${text(activity.gold.basis.text)}`
        : `Gold: ${text(activity.goldUnknownReason?.text ?? 'Unknown')}`,
    `Risk: ${text(activity.riskReason.text)}`,
    ...(activity.costCopper > 0 ? [`Cash needed: ${activity.costCopper} copper`] : []),
    '',
    ...activity.prerequisites.map(row => `- Prerequisite (${text(row.state)}): ${text(row.label.text)}${row.resolution?.text ? ` — ${text(row.resolution.text)}` : ''}`),
    ...activity.evidence.map(row => `- Evidence (${text(row.factType)}${row.isFixture ? ', fixture' : ''}${row.isStale ? ', stale' : ''}): `
        + `${text(row.source)} · ${at(row.observedAt)} — ${text(row.detail.text)}${row.link ? ` (${text(row.link)})` : ''}`),
    ...activity.assumptions.map(row => `- Assumption: ${text(row.text)}`),
    '',
];

const markdown = (advice: Advice): string => [
    '# Today advice',
    '',
    `Evaluated ${at(advice.evaluatedAt)} · ${text(advice.modelVersion)} · market ${text(advice.strip.marketKey)}`,
    ...(advice.isDemo ? ['Demo workspace: fixture inputs are not live game data.'] : []),
    ...(advice.strip.marketIsFixture ? ['Selected market uses fixture data.'] : []),
    ...(advice.strip.marketIsStale ? ['Selected market data is stale.'] : []),
    '',
    '## Ranked advice',
    '',
    ...advice.activities.flatMap(actionLines),
    '## Not shown by the advisor',
    '',
    ...advice.hidden.map(row => `- ${text(row.title.text)} (${text(labelOf(hiddenLabels, row.reason))})${row.until ? ` until ${at(row.until)}` : ''}`),
    '',
].join('\n');

const download = (body: string, type: string, extension: string): void => {
    const url = URL.createObjectURL(new Blob([body], { type }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `forever-atlas-today.${extension}`;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
};

/** Downloads the workspace advice snapshot, not an addon/Connector document. */
export const AdviceDownload = ({ advice }: { advice: Advice }) => {
    const { exports: label } = useTranslation(todayText);
    return (
        <div className='advice-download'>
            <p className='advice-download__note'>{label.adviceNote}</p>
            <ExportNotice audience={ExportAudience.Private} />
            <Button size='small' variant='outline' label={label.adviceJson} onClick={() => download(JSON.stringify(plainAdvice(advice), null, 2), 'application/json', 'json')} />
            <Button size='small' variant='outline' label={label.adviceMarkdown} onClick={() => download(markdown(advice), 'text/markdown;charset=utf-8', 'md')} />
        </div>
    );
};
