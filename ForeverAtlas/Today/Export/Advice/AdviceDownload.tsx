// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Typography } from '@mui/material';
import { type Advice, type Activity } from '../../Advice/Current/adviceTypes';
import { labelOf, todayText } from '../../todayText';

// The downloaded files are documents, not UI: their wording stays English whatever language the app shows.
const { kind: kindLabels, eligibility: eligibilityLabels, hiddenReason: hiddenLabels } = todayText.forLocale('en');

const text = (value: string): string => value.replace(/\s+/g, ' ').replace(/[\\`*_{}[\]()#+.!|<>~&-]/g, '\\$&');
const at = (value?: Date | string): string => value ? new Date(value).toISOString() : 'time unknown';

const actionLines = (activity: Activity): string[] => [
    `### ${activity.rank}. ${text(activity.title)}`,
    '',
    `${text(labelOf(kindLabels, activity.kind))} · ${text(labelOf(eligibilityLabels, activity.eligibility))}`
        + ` · ${text(activity.confidence)} · ${activity.minutes} min · score ${activity.score}${activity.hasStaleInputs ? ' · stale inputs' : ''}`,
    ...(activity.characterName ? [`Character: ${text(activity.characterName)}`] : []),
    ...(activity.deadline ? [`Deadline: ${at(activity.deadline)}`] : []),
    ...(activity.link ? [`In-app location: ${text(activity.link)}`] : []),
    '',
    `${text(activity.reasonCode)}: ${text(activity.why)}`,
    activity.gold
        ? `Gold (low / middle / high): ${activity.gold.lowCopper} / ${activity.gold.midCopper} / ${activity.gold.highCopper} copper. ${text(activity.gold.basis)}`
        : `Gold: ${text(activity.goldUnknownReason ?? 'Unknown')}`,
    `Risk: ${text(activity.riskReason)}`,
    ...(activity.costCopper > 0 ? [`Cash needed: ${activity.costCopper} copper`] : []),
    '',
    ...activity.prerequisites.map(row => `- Prerequisite (${text(row.state)}): ${text(row.label)}${row.resolution ? ` — ${text(row.resolution)}` : ''}`),
    ...activity.evidence.map(row => `- Evidence (${text(row.factType)}${row.isFixture ? ', fixture' : ''}${row.isStale ? ', stale' : ''}): `
        + `${text(row.source)} · ${at(row.observedAt)} — ${text(row.detail)}${row.link ? ` (${text(row.link)})` : ''}`),
    ...activity.assumptions.map(row => `- Assumption: ${text(row)}`),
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
    ...advice.hidden.map(row => `- ${text(row.title)} (${text(labelOf(hiddenLabels, row.reason))})${row.until ? ` until ${at(row.until)}` : ''}`),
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
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <Typography variant='body2'>{label.adviceNote}</Typography>
            <Button size='small' variant='outlined' onClick={() => download(JSON.stringify(advice, null, 2), 'application/json', 'json')}>{label.adviceJson}</Button>
            <Button size='small' variant='outlined' onClick={() => download(markdown(advice), 'text/markdown;charset=utf-8', 'md')}>{label.adviceMarkdown}</Button>
        </Box>
    );
};
