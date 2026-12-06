import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Typography } from '@mui/material';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { ShoppingListExport } from '../../../Workshop/Production/Plan/ShoppingListExport';
import { RunError, useRun } from '../../progressionShared';
import type { TurnInPlan, TurnInRange } from './Planning/Planning';
import { RemoveReputationTurnIn } from './Removing/Removing';
import { TurnInEditor } from './TurnInEditor';
import { turnInText } from './turnInText';

type Props = { workspaceId: Guid; characterId: Guid; factionId: number; plan?: TurnInPlan };

export const TurnInCard = ({ workspaceId, characterId, factionId, plan }: Props) => {
    const text = useTranslation(turnInText);
    const [editing, setEditing] = useState(false);
    const [remove] = RemoveReputationTurnIn.use();
    const { run, error, busy } = useRun();
    const recipe = plan?.recipe;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <RunError error={error} />
            {plan && <TurnInEvidence plan={plan} workspaceId={workspaceId} />}
            {editing ? <TurnInEditor {...{ workspaceId, characterId, factionId, recipe }} close={() => setEditing(false)} /> : (
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                    <Button size='small' onClick={() => setEditing(true)} disabled={busy}>{recipe ? text.edit : text.add}</Button>
                    {recipe && <Button size='small' disabled={busy} onClick={() => {
                        remove.workspaceId = workspaceId as never;
                        remove.factionId = factionId;
                        void run(remove);
                    }}>{text.remove}</Button>}
                </Box>
            )}
        </Box>
    );
};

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
            <Typography variant='subtitle2' component='h4'>{text.title}</Typography>
            <Typography variant='body2'>{fillTemplate(text.summary, { item: name, count: numbers.format(plan.recipe.itemsPerHandIn), gain: numbers.format(plan.recipe.reputationPerHandIn) })}</Typography>
            <Typography variant='body2' color='text.secondary'>{learned ? fillTemplate(text.learnedEvidence, { before: age(learned.before), after: age(learned.after) }) : text.typedEvidence}</Typography>
            {plan.itemId == null && <Typography variant='body2'>{text.unresolved}</Typography>}
            {plan.stock.map(section => (
                <Typography variant='body2' key={section.location}>{fillTemplate(text.stock, {
                    location: locations[section.location] ?? section.location,
                    quantity: section.observedQuantity == null ? text.unknown : numbers.format(section.observedQuantity),
                    ages: formatRange(age(section.newestAt), age(section.oldestAt), locale),
                })}{!section.freshAndComplete && text.partial}</Typography>
            ))}
            <Typography variant='body2'>{fillTemplate(text.handIns, { range: range(plan.handIns) })}</Typography>
            <Typography variant='body2'>{fillTemplate(text.range, { range: range(plan.reputation) })}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.stockNote}</Typography>
            {plan.hasGoal && <Typography variant='body2'>{fillTemplate(text.goal, { range: range(plan.goalShortfall), age: age(plan.standingAt) })}</Typography>}
            {plan.hasGoal && plan.shoppingQuantity == null && plan.goalShortfall?.high !== 0 && <Typography variant='body2' color='text.secondary'>{text.shoppingUnknown}</Typography>}
            {itemId != null && shoppingQuantity != null && shoppingQuantity > 0 && <Box>
                <Typography variant='body2'>{fillTemplate(text.shopping, { quantity: numbers.format(shoppingQuantity) })}</Typography>
                <ShoppingListExport workspaceId={workspaceId} fileTag='reputation' caption={text.shoppingCaption}
                    lines={[{ itemId, name, quantity: shoppingQuantity }]} />
            </Box>}
        </>
    );
};
