// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { ExportedSpecSnapshot } from '../../../Accounts/Import/SpecSnapshotExportFields';

export class AltTalentBuild {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(String) className?: string;
    @field(ExportedSpecSnapshot) snapshot?: ExportedSpecSnapshot;
    @field(Date) previousBuildAt?: Date;
}

interface WorkspaceParameters {
    workspaceId: Guid;
}

export class TalentBuildsInWorkspace extends ObservableQueryFor<AltTalentBuild[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'Compare');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.Compare.AltTalentBuild', 'Characters', 'Talents', 'Compare');
    readonly route = '/api/characters/talents/compare/talent-builds-in-workspace';
    readonly queryName = 'ForeverAtlas.Characters.Talents.Compare.AltTalentBuild.TalentBuildsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: AltTalentBuild[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(AltTalentBuild, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<AltTalentBuild[]>, SetSorting] {
        return useObservableQuery<AltTalentBuild[], TalentBuildsInWorkspace, WorkspaceParameters>(TalentBuildsInWorkspace, args, sorting);
    }
}
