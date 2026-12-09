import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { HunterPetsInWorkspace, type ObservedHunterPet } from './Roster';
import { hunterPetText } from './hunterPetText';
import './HunterPetsPanel.css';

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
        <QueryState {...query} hasData={query.hasData} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <div className='hunter-pets'>
                {query.data.map(({ characterId, characterName, pets }) => (
                    <Surface key={String(characterId)} className='hunter-pets__card'>
                        <h2 className='hunter-pets__name'>{characterName}</h2>
                        <h3 className='hunter-pets__heading'>{text.active}</h3>
                        <p className='hunter-pets__line'>{pets.active ? petLine(pets.active.pet) : text.unknown}</p>
                        {pets.active && <p className='hunter-pets__line hunter-pets__line--secondary'>{format.fill(text.at, { time: format.instant(pets.active.at) })}</p>}
                        <h3 className='hunter-pets__heading'>{text.stable}</h3>
                        {pets.stable ? <>
                            {pets.stable.pets.map((pet, index) => <p className='hunter-pets__line' key={`${index}:${pet.name}`}>{petLine(pet)}</p>)}
                            {pets.stable.pets.length === 0 && <p className='hunter-pets__line'>{text.stableEmpty}</p>}
                            <p className='hunter-pets__line hunter-pets__line--secondary'>{format.fill(text.at, { time: format.instant(pets.stable.at) })}</p>
                        </> : <p className='hunter-pets__line'>{text.unknown}</p>}
                    </Surface>
                ))}
            </div>
        </QueryState>
    );
};
