import type { Guid } from '@cratis/fundamentals';
import { formatCopper } from '../../Design/format';
import type { CommandOutcome } from '../../Design/Commands/commandFeedback';
import type { SplitDetails } from './Statement/Statement';

export type RunSplitCommand = (action: () => Promise<CommandOutcome>) => Promise<boolean>;
export interface SplitIdentity { workspaceId: Guid; splitId: Guid }
export interface SplitSectionProps { ids: SplitIdentity; details: SplitDetails; run: RunSplitCommand }
export const integer = (text: string, min: number, max = 10_000_000_000) => /^\d+$/.test(text) && Number(text) >= min && Number(text) <= max;
// formatCopper takes whole non-negative amounts; a split can end below zero when costs exceed proceeds.
export const money = (amount: number, locale?: string) => `${amount < 0 ? '-' : ''}${formatCopper(Math.abs(amount), locale)}`;
