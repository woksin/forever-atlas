// Hand-written Arc proxy until proxies can be regenerated.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface IRevokeDevice {
    deviceId?: Guid;
}

export class Revocation {
    @field(Boolean)
    applied!: boolean;
}

export class RevokeDevice extends Command<IRevokeDevice, Revocation> implements IRevokeDevice {
    static readonly sliceLocation = new ArcSliceLocation('Security', 'Pairing', 'Revoking');
    static readonly part = new PartIdentity('ForeverAtlas.Security.Pairing.Revoking.RevokeDevice', 'Security', 'Pairing', 'Revoking');
    readonly route = '/api/security/pairing/revoking';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [new PropertyDescriptor('deviceId', Guid, false)];

    #deviceId!: Guid;

    constructor() { super(Revocation, false); }

    get requestParameters(): string[] { return []; }

    get deviceId(): Guid { return this.#deviceId; }

    set deviceId(value: Guid) {
        this.#deviceId = value;
        this.propertyChanged('deviceId');
    }

    static use(initialValues?: IRevokeDevice): [RevokeDevice, SetCommandValues<IRevokeDevice>, ClearCommandValues] {
        return useCommand<RevokeDevice, IRevokeDevice, Revocation>(RevokeDevice, initialValues);
    }
}
