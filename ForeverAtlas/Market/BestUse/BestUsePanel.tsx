// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { minimumAlternativeGainPercent, clearAlternatives } from '../../Design/clearAlternatives';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useAccountRevision } from '../../Inventory/Holdings/useAccountRevision';
import { useRecipeRevision } from '../../Professions/Recipes/Observing/useRecipeRevision';
import { useMarketFormat } from '../useMarketFormat';
import { FixtureChip } from '../MarketChips';
import { formatNoteValues, ServerNote, translateNote } from '../../Localization/translateNote';
import { UsesOfHeldItem } from './BestUse';
import type { ItemUse } from './ItemUse';
import { bestUseNoteText, bestUseValueKinds } from './bestUseNoteText';
import { bestUseText } from './bestUseText';
import '../../Agenda/agenda.css';

const kindLabel = (use: ItemUse, kinds: Record<string, string>) => `${kinds[use.kind] ?? use.kind}${use.recipeName ? `: ${use.recipeName}` : ''}`;

/**
 * Which use of one held item gives the most, one answer first (ADR 0359): the best valued use as the headline with its basis,
 * the other uses only when one clearly beats it (otherwise one line says so) with every use and its basis behind a disclosure, and any use without an observed value listed with the reason instead of a guessed number.
 */
export const BestUsePanel = ({ workspaceId, marketKey, itemId }: { workspaceId: Guid; marketKey: string; itemId: number }) => {
    const text = useTranslation(bestUseText);
    const { price, dateTime, format } = useMarketFormat();
    const noteCatalog = useTranslation(bestUseNoteText);
    const formats = {
        copper: (value: string) => price(Number(value)),
        time: (value: string) => dateTime(value),
        // An item without a name is sent as its number alone.
        item: (value: string) => /^\d+$/.test(value) ? format.fill(text.itemNumber, { id: value }) : value,
        priceBasis: (value: string) => value || text.observedPrice,
    };
    const note = (value: ServerNote) => translateNote(formatNoteValues(value, bestUseValueKinds, formats), noteCatalog);
    const basisLine = (use: ItemUse) => use.basis.map(note).join('; ');
    const { revision } = useAccountRevision(workspaceId);
    const recipes = useRecipeRevision(workspaceId);
    const [result, refresh] = UsesOfHeldItem.use({ workspaceId, marketKey, itemId });
    useRefreshOn(`${revision}|${recipes}`, () => { refresh({ workspaceId, marketKey, itemId }); });
    const answer = result.isReady && result.hasData ? result.data : undefined;
    const valued = answer?.uses.filter(use => use.unitCopper != null) ?? [];
    const open = answer?.uses.filter(use => use.unitCopper == null) ?? [];
    const best = valued[0];
    const total = best?.totalCopper;
    const clear = best ? clearAlternatives(best.unitCopper, valued.slice(1).map(use => ({ use, value: use.unitCopper }))).map(candidate => candidate.use) : [];

    const useKey = (use: ItemUse) => `${use.kind}:${use.recipeId ?? use.recipeName ?? ''}`;
    const useLine = (use: ItemUse) => <>
        <strong>{kindLabel(use, text.kind)}</strong> · {format.fill(text.perUnitValue, { price: price(use.unitCopper), basis: basisLine(use) })}
    </>;

    return <QueryState {...result} hasData={result.hasData}>
        {answer && <section aria-label={text.title}>
            <h2 className='agenda-heading'>{text.title}</h2>
            <HeadlineCard
                ariaLabel={text.ariaLabel}
                label={best ? format.fill(text.headline, { use: kindLabel(best, text.kind) }) : text.title}
                value={best ? format.fill(text.perUnit, { price: price(best.unitCopper) }) : '—'}
                basis={best ? basisLine(best) : text.noneValued}>
                {best && (total != null
                    ? <p>{format.fill(text.heldTotal, { held: answer.heldQuantity, total: price(total) })}</p>
                    : <p>{text.notHeld}</p>)}
                {best?.isFixture && <FixtureChip />}
            </HeadlineCard>
            {best && (clear.length === 0
                ? <p>{format.fill(text.noClearAlternative, { threshold: minimumAlternativeGainPercent })}</p>
                : <>
                    <h3 className='agenda-heading agenda-heading--sub'>{text.alternatives}</h3>
                    <ul>{clear.map(use => <li key={useKey(use)}>{useLine(use)}</li>)}</ul>
                </>)}
            {valued.length > 1 && <details>
                <summary>{text.allUses}</summary>
                <ul>{valued.slice(1).map(use => <li key={useKey(use)}>{useLine(use)}</li>)}</ul>
            </details>}
            {open.length > 0 && <>
                <h3 className='agenda-heading agenda-heading--sub'>{text.unavailable}</h3>
                <ul>{open.map((use, index) => <li key={`${use.kind}:${use.recipeId ?? index}`}>
                    <strong>{kindLabel(use, text.kind)}</strong> · {use.unavailable && note(use.unavailable)}{use.basis.length > 0 ? ` (${basisLine(use)})` : ''}
                </li>)}</ul>
            </>}
        </section>}
    </QueryState>;
};
