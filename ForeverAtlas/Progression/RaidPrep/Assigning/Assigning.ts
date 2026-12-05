// Hand-written Arc proxy; replace on the next proxy generation.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { PartIdentity, PropertyDescriptor, SliceLocation } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IAssignRaidPrep {
    workspaceId?: Guid;
    assignmentId?: Guid;
    templateId?: Guid;
    characterId?: Guid;
    raidPlanId?: Guid;
    role?: string;
}

export class AssignRaidPrep extends Command<IAssignRaidPrep> implements IAssignRaidPrep {
    static readonly sliceLocation = new SliceLocation('Progression', 'RaidPrep', 'Assigning');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.RaidPrep.Assigning.AssignRaidPrep', 'Progression', 'RaidPrep', 'Assigning');
    readonly route = '/api/progression/raid-prep/assigning';
    readonly treatWarningsAsErrors = false;
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('assignmentId', Guid, false),
        new PropertyDescriptor('templateId', Guid, false),
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('raidPlanId', Guid, true),
        new PropertyDescriptor('role', String, true),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #assignmentId?: Guid;
    #templateId?: Guid;
    #characterId?: Guid;
    #raidPlanId?: Guid;
    #role?: string;

    constructor() {
        super(Object, false);
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get assignmentId(): Guid | undefined { return this.#assignmentId; }
    set assignmentId(value: Guid | undefined) {
        this.#assignmentId = value;
        this.propertyChanged('assignmentId');
    }

    get templateId(): Guid | undefined { return this.#templateId; }
    set templateId(value: Guid | undefined) {
        this.#templateId = value;
        this.propertyChanged('templateId');
    }

    get characterId(): Guid | undefined { return this.#characterId; }
    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }

    get raidPlanId(): Guid | undefined { return this.#raidPlanId; }
    set raidPlanId(value: Guid | undefined) {
        this.#raidPlanId = value;
        this.propertyChanged('raidPlanId');
    }

    get role(): string | undefined { return this.#role; }
    set role(value: string | undefined) {
        this.#role = value;
        this.propertyChanged('role');
    }

    static use(initialValues?: IAssignRaidPrep): [AssignRaidPrep, SetCommandValues<IAssignRaidPrep>, ClearCommandValues] {
        return useCommand<AssignRaidPrep, IAssignRaidPrep>(AssignRaidPrep, initialValues);
    }
}
