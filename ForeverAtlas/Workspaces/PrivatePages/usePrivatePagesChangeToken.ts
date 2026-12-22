import type { Guid } from '@cratis/fundamentals';
import { PrivatePagesChangedInWorkspace } from './PrivatePagesChanged';

/** Private pages keep their one-shot reads; a failed or pending signal is not a reason to reread. */
export const usePrivatePagesChangeToken = (workspaceId: Guid) => {
    const [signal] = PrivatePagesChangedInWorkspace.use({ workspaceId });
    return signal.isReady && signal.isSuccess && signal.isAuthorized ? signal.data?.token?.toString() : undefined;
};
