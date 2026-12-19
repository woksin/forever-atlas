export const notificationHistoryKey = (workspaceId, kind, candidateKey) => JSON.stringify([workspaceId, kind, candidateKey]);

const claims = new Set();
const afterClaim = new Map();
export const whenClaimed = (workspaceId, callback) => afterClaim.set(workspaceId, callback);

export const isNotificationClaimed = async (workspaceId, kind, candidateKey) =>
    claims.has(notificationHistoryKey(workspaceId, kind, candidateKey));

export const claimNotifications = async (workspaceId, _, keys, shouldHold) => {
    const claimed = new Set(keys.filter(key => !claims.has(key)));
    for (const key of claimed) claims.add(key);
    const held = claimed.size > 0 && shouldHold();
    afterClaim.get(workspaceId)?.();
    afterClaim.delete(workspaceId);
    return { claimed, held };
};

export const claimOpportunityNotifications = (workspaceId, candidates, shouldHold) =>
    claimNotifications(workspaceId, 'opportunities', candidates.map(([key]) => key), shouldHold);
export const holdNotifications = async () => {};
export const holdOpportunityNotifications = async () => {};
export const readLegacyAgendaHistory = () => new Set();
export const takeHeldNotifications = async () => ({});
