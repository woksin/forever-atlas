// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class CatalogCoverageGaps {
    @field(Number)
    count!: number;
    @field(String, true)
    sample!: string[];
}

export class CatalogCoverageArea {
    @field(String)
    key!: string;
    @field(Number)
    entries!: number;
    @field(Number)
    verified!: number;
    @field(Number)
    unverified!: number;
    @field(Number)
    foreverUnknown!: number;
    @field(String)
    version?: string;
    @field(String)
    build?: string;
    @field(String)
    freshness!: string;
    @field(CatalogCoverageGaps)
    gaps?: CatalogCoverageGaps;
    @field(Number)
    mismatchedVersionReferences?: number;
}

export class CatalogCoverageReport {
    @field(String)
    observedBuild?: string;
    @field(CatalogCoverageArea, true)
    areas!: CatalogCoverageArea[];
}

export interface CatalogCoverageForWorkspaceParameters {
    workspaceId: Guid;
}

export class CatalogCoverageForWorkspace extends QueryFor<CatalogCoverageReport, CatalogCoverageForWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Settings', 'CatalogCoverage', 'Report');
    static readonly part = new PartIdentity('ForeverAtlas.Settings.CatalogCoverage.Report.CatalogCoverageReport', 'Settings', 'CatalogCoverage', 'Report');
    readonly route = '/api/settings/catalog-coverage/report/catalog-coverage-for-workspace';
    readonly queryName = 'ForeverAtlas.Settings.CatalogCoverage.Report.CatalogCoverageReport.CatalogCoverageForWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CatalogCoverageReport = {} as CatalogCoverageReport;
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(CatalogCoverageReport, false); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: CatalogCoverageForWorkspaceParameters) {
        return useQuery<CatalogCoverageReport, CatalogCoverageForWorkspace, CatalogCoverageForWorkspaceParameters>(CatalogCoverageForWorkspace, args);
    }
}
