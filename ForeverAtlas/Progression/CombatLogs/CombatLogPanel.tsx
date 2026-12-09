import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { Panel } from '../progressionShared';
import { CombatLogFile, CombatLogsInWorkspace } from './Listing/Listing';
import { CombatLogUpload } from './CombatLogUpload';
import { combatLogText } from './combatLogText';
import './CombatLogs.css';

type Raid = CombatLogFile['capture']['raids'][number];
type Character = { id: Guid; name: string };

const RaidObservations = ({ raid, names }: { raid: Raid; names: ReadonlyMap<string, string> }) => {
    const text = useTranslation(combatLogText);
    const format = useMessageFormat();
    const uses = new Map<string, { character: string; itemId: number; count: number }>();
    for (const use of raid.uses) {
        const key = `${use.characterId}:${use.itemId}`;
        const previous = uses.get(key);
        if (previous) previous.count++;
        else uses.set(key, { character: names.get(String(use.characterId)) ?? text.unknownCharacter, itemId: use.itemId, count: 1 });
    }
    const attempts = new Map<string, { count: number; wins: number; unknown: number }>();
    for (const attempt of raid.attempts) {
        const counts = attempts.get(attempt.boss) ?? { count: 0, wins: 0, unknown: 0 };
        counts.count++;
        if (attempt.success === true) counts.wins++;
        if (attempt.success == null) counts.unknown++;
        attempts.set(attempt.boss, counts);
    }
    return (
        <div className='combat-log-panel__raid'>
            <p className='combat-log-panel__heading'>{raid.instance} · {format.instant(raid.enteredAt)}</p>
            {uses.size === 0 && <p className='combat-log-panel__line'>{text.unknownUses}</p>}
            {[...uses].map(([key, row]) => <p key={key} className='combat-log-panel__line'>{format.fill(text.uses, row)}</p>)}
            {attempts.size === 0 && <p className='combat-log-panel__line'>{text.unknownAttempts}</p>}
            {[...attempts].map(([boss, row]) => <p key={boss} className='combat-log-panel__line'>{format.fill(text.attempts, { boss, ...row })}</p>)}
        </div>
    );
};

const CombatLogResults = ({ workspaceId, characters }: { workspaceId: Guid; characters: Character[] }) => {
    const text = useTranslation(combatLogText);
    const format = useMessageFormat();
    const [query] = CombatLogsInWorkspace.use({ workspaceId });
    const files = [...(query.data ?? [])].sort((a, b) => (b.capture.endedAt ? new Date(b.capture.endedAt).getTime() : 0) -
        (a.capture.endedAt ? new Date(a.capture.endedAt).getTime() : 0));
    const names = new Map(characters.map(character => [character.id.toString(), character.name]));
    return (
        <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={!files.length} emptyMessage={text.noLogs}>
            {files.map(({ id, capture }) => (
                <Surface key={id.toString()} as='section' className='combat-log-panel__file'>
                    {capture.partial && <Tag value={text.partial} severity='warn' />}
                    <p className='combat-log-panel__heading'>{capture.startedAt != null && capture.endedAt != null
                        ? format.fill(text.range, { start: format.instant(capture.startedAt), end: format.instant(capture.endedAt) }) : text.noRange}</p>
                    <p className='combat-log-panel__line'>{format.fill(text.deathCount, { count: capture.deaths.length })}</p>
                    {!capture.raids.length && <p className='combat-log-panel__line'>{text.noRaids}</p>}
                    {capture.raids.map((raid, index) => <RaidObservations key={index} raid={raid} names={names} />)}
                </Surface>
            ))}
        </QueryState>
    );
};

export const CombatLogPanel = ({ workspaceId, characters }: { workspaceId: Guid; characters: Character[] }) => {
    const text = useTranslation(combatLogText);
    return (
        <Panel title={text.title}>
            <p className='combat-log-panel__unverified'>{text.unverified}</p>
            <CombatLogUpload workspaceId={workspaceId} />
            <CombatLogResults workspaceId={workspaceId} characters={characters} />
        </Panel>
    );
};
