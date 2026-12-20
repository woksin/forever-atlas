import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../Design/Planning';
import { formatCopper } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AbandonWeeklyChallenge } from './Abandoning/Abandoning';
import { AcceptWeeklyChallenge } from './Accepting/Accepting';
import { WeeklyChallengesInWorkspace } from './Progress/Progress';
import { WeeklyChallengeSuggestions, type ChallengeSuggestion } from './Suggesting/Suggestions';
import { challengesText } from './challengesText';

const maxAccepted = 3;

export const ChallengesCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(challengesText);
    const { fill, locale, number } = useMessageFormat();
    const [timeZoneId] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone);
    const [progress] = WeeklyChallengesInWorkspace.use({ workspaceId, timeZoneId });
    const [suggestions] = WeeklyChallengeSuggestions.use({ workspaceId, timeZoneId });
    const [accept] = AcceptWeeklyChallenge.use();
    const [abandon] = AbandonWeeklyChallenge.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const weekStart = progress.data?.weekStart;
    if (!weekStart || !progress.isAuthorized || !progress.isSuccess || !suggestions.isAuthorized || !suggestions.isSuccess) return null;

    const accepted = progress.data?.entries ?? [];
    const available = suggestions.data?.weekStart === weekStart
        ? suggestions.data.entries.filter(row => !accepted.some(entry => entry.kind === row.kind)) : [];
    if (accepted.length === 0 && available.length === 0) return null;

    const update = async (apply: () => Promise<{ isSuccess: boolean }>) => {
        if (busy) return;
        setBusy(true);
        setFailed(false);
        try { setFailed(!(await apply()).isSuccess); } catch { setFailed(true); } finally { setBusy(false); }
    };
    const amount = (kind: string, value: number) => kind === 'farm-rate' ? formatCopper(value, locale) : number(value);
    const label = (row: Pick<ChallengeSuggestion, 'kind' | 'target' | 'routeName' | 'characterName'>) => fill(text.kinds[row.kind as keyof typeof text.kinds], {
        target: amount(row.kind, row.target), route: row.routeName ?? '', character: row.characterName ?? text.unknownCharacter,
    });
    const acceptOne = (row: ChallengeSuggestion) => update(() => {
        accept.workspaceId = workspaceId;
        accept.weekStart = weekStart;
        accept.timeZoneId = timeZoneId;
        accept.kind = row.kind;
        accept.target = row.target;
        accept.characterId = row.characterId ?? undefined;
        accept.routeName = row.routeName ?? undefined;
        return accept.execute();
    });
    const abandonOne = (challengeId: Guid) => update(() => {
        abandon.workspaceId = workspaceId;
        abandon.challengeId = challengeId;
        return abandon.execute();
    });

    return <Panel title={text.title}>
        <p>{text.intro}</p>
        <ul>
            {accepted.map(row => <li key={row.challengeId.toString()}>
                {label(row)} · {row.completedAt ? text.complete : fill(text.progress, { value: amount(row.kind, row.progress), target: amount(row.kind, row.target) })}
                {row.kind === 'auctions' && <> · {row.sellThrough == null ? text.unknownRate : fill(text.sellThrough, { rate: number(Math.floor(row.sellThrough)) })}</>}{' '}
                {!row.completedAt && <Button label={text.abandon} variant='ghost' size='small' disabled={busy} onClick={() => void abandonOne(row.challengeId)} />}
            </li>)}
            {available.map(row => <li key={row.kind}>
                {label(row)}{' '}
                <Button label={text.accept} variant='outline' size='small' disabled={busy || accepted.length >= maxAccepted} onClick={() => void acceptOne(row)} />
            </li>)}
        </ul>
        {failed && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
    </Panel>;
};
