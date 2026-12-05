// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until Observing.ts is generated.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import type { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { TalentTabObservation } from '../../../Accounts/Import/TalentsExportFields';

export class CharacterTalents {
    @field(Guid)
    id!: Guid;
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(TalentTabObservation, true)
    tabs!: TalentTabObservation[];
    @field(Number)
    unspentPoints?: number;
}

interface TalentsForCharacterParameters {
    characterId: Guid;
}

export class TalentsForCharacter extends ObservableQueryFor<CharacterTalents[], TalentsForCharacterParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'Observing');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.Observing.CharacterTalents', 'Characters', 'Talents', 'Observing');
    readonly route = '/api/characters/talents/observing/talents-for-character';
    readonly queryName = 'ForeverAtlas.Characters.Talents.Observing.CharacterTalents.TalentsForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterTalents[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('characterId', Guid, false)];

    characterId!: Guid;

    constructor() {
        super(CharacterTalents, true);
    }

    get requiredRequestParameters(): string[] { return ['characterId']; }

    static use(args: TalentsForCharacterParameters, sorting?: Sorting): [QueryResultWithState<CharacterTalents[]>, SetSorting] {
        return useObservableQuery<CharacterTalents[], TalentsForCharacter, TalentsForCharacterParameters>(TalentsForCharacter, args, sorting);
    }
}
