// Hand-written Arc proxy until proxies can be regenerated.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { field } from '@cratis/fundamentals';

export interface ISetLanAccess {
    enabled?: boolean;
}

export class LanAccessChange {
    @field(Boolean)
    applied!: boolean;
}

export class SetLanAccess extends Command<ISetLanAccess, LanAccessChange> implements ISetLanAccess {
    static readonly sliceLocation = new ArcSliceLocation('Security', 'Pairing', 'Access');
    static readonly part = new PartIdentity('ForeverAtlas.Security.Pairing.Access.SetLanAccess', 'Security', 'Pairing', 'Access');
    readonly route = '/api/security/pairing/access';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [new PropertyDescriptor('enabled', Boolean, false)];

    #enabled!: boolean;

    constructor() { super(LanAccessChange, false); }

    get requestParameters(): string[] { return []; }

    get enabled(): boolean { return this.#enabled; }

    set enabled(value: boolean) {
        this.#enabled = value;
        this.propertyChanged('enabled');
    }

    static use(initialValues?: ISetLanAccess): [SetLanAccess, SetCommandValues<ISetLanAccess>, ClearCommandValues] {
        return useCommand<SetLanAccess, ISetLanAccess, LanAccessChange>(SetLanAccess, initialValues);
    }
}
