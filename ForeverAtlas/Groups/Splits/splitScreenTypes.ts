import type { Guid } from '@cratis/fundamentals';
import type { CommandOutcome } from '../../Design/Commands/commandFeedback';
import type { SplitDetails } from './Statement/Statement';

export type RunSplitCommand = (action: () => Promise<CommandOutcome>) => Promise<boolean>;
export interface SplitIdentity { workspaceId: Guid; splitId: Guid }
export interface SplitSectionProps { ids: SplitIdentity; details: SplitDetails; run: RunSplitCommand }
export const integer = (text: string, min: number, max = 10_000_000_000) => /^\d+$/.test(text) && Number(text) >= min && Number(text) <= max;
export const copper = (amount: number) => `${amount.toLocaleString()} c`;
