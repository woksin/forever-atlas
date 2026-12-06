import type { Guid } from '@cratis/fundamentals';
import { LevelingQueueInWorkspace, type LevelingQueueEntry } from '../Queue/Queue';
import { RestedXpInWorkspace, type RestedXpAlt } from '../RestedXp/RestedXp';
import { LevelingTargetsInWorkspace } from './Targets';
import type { LevelingTarget } from '../LevelingTarget';

// Read only published query values. Missing evidence is distinct from a measured zero.
const outlook = (target: LevelingTarget, queue?: LevelingQueueEntry, rested?: RestedXpAlt) => {
    const eta = queue?.eta;
    const remaining = eta?.level != null ? Math.max(0, target.level - eta.level) : undefined;
    const scale = (pace?: LevelingQueueEntry['eta']['playedTime']) => ({
        minimumSeconds: remaining != null && pace?.minimumSeconds != null ? pace.minimumSeconds * remaining : undefined,
        maximumSeconds: remaining != null && pace?.maximumSeconds != null ? pace.maximumSeconds * remaining : undefined,
        sampleCount: pace?.sampleCount ?? 0,
    });
    const bar = rested?.xpMaxAtLogout;
    const spent = rested?.observedXpAtLogout;
    const fresh = rested?.latestLogout != null && (queue?.levelObservedAt == null || rested.latestLogout >= queue.levelObservedAt);
    const saving = remaining && fresh && bar != null && bar > 0 && spent != null && spent >= 0 && spent < bar && rested?.forecast != null
        ? (eta?.playedTime.minimumSeconds ?? 0) * Math.min(rested.forecast.high, (bar - spent) / 2) / bar : 0;
    return { target, character: { name: queue?.name ?? rested?.name ?? target.characterId.toString(), level: eta?.level,
        levelObservedAt: queue?.levelObservedAt }, pace: { played: scale(eta?.playedTime), calendar: scale(eta?.calendarTime) },
        rested: { forecast: rested?.forecast, saving } };
};
export type LevelingTargetOutlook = ReturnType<typeof outlook>;

export const useTargetOutlooks = (workspaceId: Guid) => {
    const [books] = LevelingTargetsInWorkspace.use({ workspaceId });
    const [queue] = LevelingQueueInWorkspace.use({ workspaceId });
    const [bank] = RestedXpInWorkspace.use({ workspaceId });
    const byOwner = new Map((queue.isAuthorized && queue.isSuccess ? queue.data : []).map(row => [row.characterId.toString(), row]));
    const byAlt = new Map((bank.isAuthorized && bank.isSuccess ? bank.data : undefined)?.alts?.map(row => [row.id.toString(), row]));
    const entries = (books.isAuthorized && books.isSuccess ? books.data : []).find(book => book.id.toString() === workspaceId.toString())?.entries ?? [];
    return { isSuccess: books.isSuccess, isAuthorized: books.isAuthorized, hasData: books.hasData, isPerforming: books.isPerforming,
        data: entries.map(target => outlook(target, byOwner.get(target.characterId.toString()), byAlt.get(target.characterId.toString())))
            .sort((a, b) => a.target.date.toString().localeCompare(b.target.date.toString())) };
};
