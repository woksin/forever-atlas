import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { ShoppingListExport } from '../../../Workshop/Production/Plan/ShoppingListExport';
import { RunError, useRunner } from '../../progressionShared';
import { CommandRunViewModel } from '../../CommandRunViewModel';
import type { TurnInPlan, TurnInRange } from './Planning/Planning';
import { RemoveReputationTurnIn } from './Removing/Removing';
import { TurnInEditor } from './TurnInEditor';
import { turnInText } from './turnInText';
import '../Reputation.css';

type Props = { workspaceId: Guid; characterId: Guid; factionId: number; plan?: TurnInPlan };

export const TurnInCard = withViewModel<CommandRunViewModel, Props>(CommandRunViewModel, ({ viewModel, props: { workspaceId, characterId, factionId, plan } }) => {
    const text = useTranslation(turnInText);
    const [editing, setEditing] = useState(false);
    const [remove] = RemoveReputationTurnIn.use();
    const { run, error, busy } = useRunner(viewModel);
    const recipe = plan?.recipe;
    return (
        <div className='reputation-stack reputation-stack--tight'>
            <RunError error={error} />
            {plan && <TurnInEvidence plan={plan} workspaceId={workspaceId} />}
            {editing ? <TurnInEditor {...{ workspaceId, characterId, factionId, recipe }} close={() => setEditing(false)} /> : (
                <div className='reputation-row'>
                    <Button size='small' variant='ghost' onClick={() => setEditing(true)} disabled={busy}>{recipe ? text.edit : text.add}</Button>
                    {recipe && <Button size='small' variant='ghost' disabled={busy} onClick={() => {
                        remove.workspaceId = workspaceId as never;
                        remove.factionId = factionId;
                        void run(remove);
                    }}>{text.remove}</Button>}
                </div>
            )}
        </div>
    );
});

const TurnInEvidence = ({ plan, workspaceId }: { plan: TurnInPlan; workspaceId: Guid }) => {
    const text = useTranslation(turnInText);
    const locale = useLocale()?.formatLocale;
    const numbers = new Intl.NumberFormat(locale);
    const now = new Date();
    const age = (at?: Date | string | null) => at ? formatRelative(at, now, locale) : text.unknown;
    const range = (value?: TurnInRange | null) => value ? formatRange(numbers.format(value.low), numbers.format(value.high), locale) : text.unknown;
    const name = plan.itemName ?? fillTemplate(text.itemNumber, { id: plan.itemId ?? plan.recipe.itemId ?? text.unknown });
    const learned = plan.recipe.observation;
    const locations: Record<string, string> = { bags: text.bags, bank: text.bank, mail: text.mail };
    const { itemId, shoppingQuantity } = plan;
    return (
        <>
            <h4 className='reputation-subheading'>{text.title}</h4>
            <p className='reputation-body'>{fillTemplate(text.summary, { item: name, count: numbers.format(plan.recipe.itemsPerHandIn), gain: numbers.format(plan.recipe.reputationPerHandIn) })}</p>
            <p className='reputation-body reputation-muted'>{learned ? fillTemplate(text.learnedEvidence, { before: age(learned.before), after: age(learned.after) }) : text.typedEvidence}</p>
            {plan.itemId == null && <p className='reputation-body'>{text.unresolved}</p>}
            {plan.stock.map(section => (
                <p key={section.location} className='reputation-body'>{fillTemplate(text.stock, {
                    location: locations[section.location] ?? section.location,
                    quantity: section.observedQuantity == null ? text.unknown : numbers.format(section.observedQuantity),
                    ages: formatRange(age(section.newestAt), age(section.oldestAt), locale),
                })}{!section.freshAndComplete && text.partial}</p>
            ))}
            <p className='reputation-body'>{fillTemplate(text.handIns, { range: range(plan.handIns) })}</p>
            <p className='reputation-body'>{fillTemplate(text.range, { range: range(plan.reputation) })}</p>
            <p className='reputation-body reputation-muted'>{text.stockNote}</p>
            {plan.hasGoal && <p className='reputation-body'>{fillTemplate(text.goal, { range: range(plan.goalShortfall), age: age(plan.standingAt) })}</p>}
            {plan.hasGoal && plan.shoppingQuantity == null && plan.goalShortfall?.high !== 0 && <p className='reputation-body reputation-muted'>{text.shoppingUnknown}</p>}
            {itemId != null && shoppingQuantity != null && shoppingQuantity > 0 && <div>
                <p className='reputation-body'>{fillTemplate(text.shopping, { quantity: numbers.format(shoppingQuantity) })}</p>
                <ShoppingListExport workspaceId={workspaceId} fileTag='reputation' caption={text.shoppingCaption}
                    lines={[{ itemId, name, quantity: shoppingQuantity }]} />
            </div>}
        </>
    );
};
