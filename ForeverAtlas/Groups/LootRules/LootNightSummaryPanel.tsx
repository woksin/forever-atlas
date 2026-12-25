import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import { useGoalItems } from '../../Goals/Tree/useGoalItems';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { LootDecisionRow } from './Listing/Listing';
import { awardDays, lootNightSummary } from './lootNightSummary';
import { lootRulesText, nightSummaryText } from './lootRulesText';

/** Awards grouped by raid. The page lists awards newest first, so the latest raid comes first. */
const raidsOf = (awards: LootDecisionRow[]) => {
    const raids = new Map<string, LootDecisionRow[]>();
    awards.forEach(row => {
        const id = row.decision.raidId.toString();
        raids.set(id, [...raids.get(id) ?? [], row]);
    });
    return [...raids].map(([id, rows]) => ({ id, rows, label: rows.find(row => row.raidLabel)?.raidLabel }));
};

const NightSummary = ({ workspaceId, awards, member }: { workspaceId: Guid; awards: LootDecisionRow[]; member: (id: Guid) => string }) => {
    const text = useTranslation(nightSummaryText);
    const rulesText = useTranslation(lootRulesText);
    const format = useMessageFormat();
    const appLanguage = useLocale()?.formatLocale?.startsWith('nb') ? 'nb' : 'en';
    const { names } = useGoalItems(workspaceId);
    const [chosenRaid, setRaid] = useState<string>();
    const [chosenLanguage, setLanguage] = useState<'en' | 'nb'>();
    const [withWinners, setWithWinners] = useState(true);
    const [withRaid, setWithRaid] = useState(false);
    const [copied, setCopied] = useState<{ message: string; status: string }>();
    const raids = raidsOf(awards);
    const raid = raids.find(row => row.id === chosenRaid) ?? raids[0];
    const language = chosenLanguage ?? appLanguage;
    const message = lootNightSummary({ awards: raid.rows, language, itemNames: names,
        winner: withWinners ? row => member(row.decision.award.winner) : undefined, raidLabel: withRaid ? raid.label : undefined });
    const copy = async () => {
        try { await navigator.clipboard.writeText(message); setCopied({ message, status: text.copied }); }
        catch { setCopied({ message, status: rulesText.copyFailed }); }
    };
    return <>
        <p className='agenda-secondary'>{text.help}</p>
        <div className='groups-actions'>
            <LabeledDropdown label={rulesText.raid} value={raid.id} onChange={setRaid} options={raids.map(row => ({ value: row.id,
                label: [row.label, awardDays([...row.rows].reverse(), format.locale)].filter(Boolean).join(' · ') }))} />
            <LabeledDropdown label={rulesText.cardLanguage} value={language} onChange={setLanguage}
                options={[{ value: 'en', label: 'English' }, { value: 'nb', label: 'Norsk bokmål' }]} />
        </div>
        <Checkbox checked={withWinners} onChange={() => setWithWinners(!withWinners)} label={text.winners} />
        {raid.label && <Checkbox checked={withRaid} onChange={() => setWithRaid(!withRaid)} label={text.raidLabel} />}
        <ShareableTextPreview value={message} />
        <div><Button variant='outline' onClick={() => { void copy(); }}>{text.copy}</Button></div>
        {copied?.message === message && <p role='status'>{copied.status}</p>}
    </>;
};

/** Who got what in one raid, as text to copy. Nothing is sent and no choice is remembered. */
export const LootNightSummaryPanel = (props: { workspaceId: Guid; awards: LootDecisionRow[]; member: (id: Guid) => string }) => {
    const text = useTranslation(nightSummaryText);
    const [open, setOpen] = useState(false);
    if (props.awards.length === 0) return null;
    return <Surface className='agenda-panel loot-night-summary'>
        <details className='agenda-details' open={open} onToggle={event => setOpen(event.currentTarget.open)}>
            <summary>{text.title}</summary>
            {open && <div className='agenda-stack'><NightSummary {...props} /></div>}
        </details>
    </Surface>;
};
