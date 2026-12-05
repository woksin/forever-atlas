import { Fields, field } from '@cratis/fundamentals';
import { InstanceRecap } from '../../Progression/Instances/Recaps/RecapQuery';
import { ExportedSections } from './AccountExport';

class ExportedInstanceRecaps {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(InstanceRecap, true) rows!: InstanceRecap[];
}

// Keep evidence through preview/confirmation until the AccountExport proxy is regenerated.
export function registerBatch8ExportFields() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'instanceRecaps')) {
        Fields.addFieldToType(ExportedSections, 'instanceRecaps', ExportedInstanceRecaps, false, [], []);
    }
}
