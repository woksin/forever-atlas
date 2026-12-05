// Hand-written Arc proxy until proxies can be regenerated.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class PairedDeviceSummary {
    @field(Guid)
    id!: Guid;
    @field(String)
    name!: string;
    @field(Date)
    createdAt!: Date;
    @field(Date)
    lastSeenAt!: Date;
    @field(Date)
    expiresAt!: Date;
}

export class PairingStatus {
    @field(String)
    lanUrl?: string;
    @field(Boolean)
    enabled!: boolean;
    @field(Boolean)
    canCreateCode!: boolean;
    @field(PairedDeviceSummary, true)
    devices!: PairedDeviceSummary[];
    @field(Boolean)
    allowInsecureLan!: boolean;
}

export class LocalPairingStatus extends QueryFor<PairingStatus> {
    static readonly sliceLocation = new ArcSliceLocation('Security', 'Pairing', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Security.Pairing.Listing.PairingStatus', 'Security', 'Pairing', 'Listing');
    readonly route = '/api/security/pairing/listing/local-pairing-status';
    readonly queryName = 'ForeverAtlas.Security.Pairing.Listing.PairingStatus.LocalPairingStatus';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as PairingStatus;
    readonly parameterDescriptors: ParameterDescriptor[] = [];

    constructor() { super(PairingStatus, false); }

    get requiredRequestParameters(): string[] { return []; }

    static use() {
        return useQuery<PairingStatus, LocalPairingStatus>(LocalPairingStatus);
    }
}
