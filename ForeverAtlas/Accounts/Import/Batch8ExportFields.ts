import { Fields, field } from '@cratis/fundamentals';
import { InstanceRecap } from '../../Progression/Instances/Recaps/RecapQuery';
import { RareSighting } from '../../Progression/Sightings/Observing/SightingQuery';
import { ExportedHunterPets } from '../../Characters/Pets/Roster/HunterPetQuery';
import { DisenchantReceipt } from '../../Workshop/Enchanting/Yields/DisenchantYieldQuery';
import { ExportedSections } from './AccountExport';

class ExportedInstanceRecaps {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(InstanceRecap, true) rows!: InstanceRecap[];
}

class ExportedRareSightings {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(RareSighting, true) rows!: RareSighting[];
}

class ExportedDisenchantYields {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(DisenchantReceipt, true) rows!: DisenchantReceipt[];
}

// Keep evidence through preview/confirmation until the AccountExport proxy is regenerated.
export function registerBatch8ExportFields() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'disenchantYields')) {
        Fields.addFieldToType(ExportedSections, 'disenchantYields', ExportedDisenchantYields, false, [], []);
    }
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'hunterPets')) {
        Fields.addFieldToType(ExportedSections, 'hunterPets', ExportedHunterPets, false, [], []);
    }
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'rareSightings')) {
        Fields.addFieldToType(ExportedSections, 'rareSightings', ExportedRareSightings, false, [], []);
    }
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'instanceRecaps')) {
        Fields.addFieldToType(ExportedSections, 'instanceRecaps', ExportedInstanceRecaps, false, [], []);
    }
}
