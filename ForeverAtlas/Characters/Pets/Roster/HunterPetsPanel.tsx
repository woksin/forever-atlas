import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Card, CardContent, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { HunterPetsInWorkspace, type ObservedHunterPet } from './HunterPetQuery';
import { hunterPetText } from './hunterPetText';

export const HunterPetsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = HunterPetsInWorkspace.use({ workspaceId });
    const text = useTranslation(hunterPetText);
    const format = useMessageFormat();
    const petLine = (pet: ObservedHunterPet) => {
        const happiness = [text.unhappy, text.content, text.happy][(pet.happiness ?? 0) - 1];
        return [pet.name, format.fill(text.family, { family: pet.family ?? text.unknown }),
            format.fill(text.level, { level: pet.level ?? text.unknown }), format.fill(text.loyalty, { loyalty: pet.loyalty ?? text.unknown }),
            format.fill(text.happiness, { happiness: happiness ?? text.unknown })].join(' · ');
    };
    return (
        <QueryState {...query} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <Stack spacing={2}>
                {query.data.map(({ characterId, characterName, pets }) => (
                    <Card key={String(characterId)} variant='outlined'>
                        <CardContent>
                            <Typography component='h2' variant='h6'>{characterName}</Typography>
                            <Typography component='h3' variant='subtitle1'>{text.active}</Typography>
                            <Typography>{pets.active ? petLine(pets.active.pet) : text.unknown}</Typography>
                            {pets.active && <Typography color='text.secondary'>{format.fill(text.at, { time: format.instant(pets.active.at) })}</Typography>}
                            <Typography component='h3' variant='subtitle1'>{text.stable}</Typography>
                            {pets.stable ? <>
                                {pets.stable.pets.map((pet, index) => <Typography key={`${index}:${pet.name}`}>{petLine(pet)}</Typography>)}
                                {pets.stable.pets.length === 0 && <Typography>{text.stableEmpty}</Typography>}
                                <Typography color='text.secondary'>{format.fill(text.at, { time: format.instant(pets.stable.at) })}</Typography>
                            </> : <Typography>{text.unknown}</Typography>}
                        </CardContent>
                    </Card>
                ))}
            </Stack>
        </QueryState>
    );
};
