import { Box, Chip, Paper, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { Panel } from '../progressionShared';
import { CombatLogFile, CombatLogsInWorkspace } from './Listing/Listing';
import { CombatLogUpload } from './CombatLogUpload';
import { combatLogText } from './combatLogText';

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
        <Box sx={{ borderTop: 1, borderColor: 'divider', mt: 1, pt: 1 }}>
            <Typography variant='subtitle2'>{raid.instance} · {format.instant(raid.enteredAt)}</Typography>
            {uses.size === 0 && <Typography variant='body2'>{text.unknownUses}</Typography>}
            {[...uses].map(([key, row]) => <Typography key={key} variant='body2'>{format.fill(text.uses, row)}</Typography>)}
            {attempts.size === 0 && <Typography variant='body2'>{text.unknownAttempts}</Typography>}
            {[...attempts].map(([boss, row]) => <Typography key={boss} variant='body2'>{format.fill(text.attempts, { boss, ...row })}</Typography>)}
        </Box>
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
        <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={!files.length} emptyMessage={text.noLogs}>
            {files.map(({ id, capture }) => (
                <Paper key={id.toString()} variant='outlined' sx={{ p: 1.5 }}>
                    {capture.partial && <Chip size='small' label={text.partial} color='warning' />}
                    <Typography variant='subtitle2'>{capture.startedAt != null && capture.endedAt != null
                        ? format.fill(text.range, { start: format.instant(capture.startedAt), end: format.instant(capture.endedAt) }) : text.noRange}</Typography>
                    <Typography variant='body2'>{format.fill(text.deathCount, { count: capture.deaths.length })}</Typography>
                    {!capture.raids.length && <Typography variant='body2'>{text.noRaids}</Typography>}
                    {capture.raids.map((raid, index) => <RaidObservations key={index} raid={raid} names={names} />)}
                </Paper>
            ))}
        </QueryState>
    );
};

export const CombatLogPanel = ({ workspaceId, characters }: { workspaceId: Guid; characters: Character[] }) => {
    const text = useTranslation(combatLogText);
    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='warning.main'>{text.unverified}</Typography>
            <CombatLogUpload workspaceId={workspaceId} />
            <CombatLogResults workspaceId={workspaceId} characters={characters} />
        </Panel>
    );
};
