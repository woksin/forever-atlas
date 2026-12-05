// Hand-written in generated Arc style. No proxy generator was run for this change.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import { CharacterRole } from '../../../Characters/Roster/Roles/CharacterRole';
import { BulkEditAction } from './BulkEditAction';

export interface BulkWantedRow { ownerId: Guid; itemId: number }
export interface BulkRestockTarget { itemId: number; itemName?: string; targetQuantity: number; note?: string }
export interface BulkRestockProfile { characterId: Guid; before: BulkRestockTarget[]; after: BulkRestockTarget[] }
export interface BulkReminderRow { id: Guid; until?: Date; occurrenceDueAt?: Date }

export interface IApplyBulkEdit {
    action?: BulkEditAction;
    characterId?: Guid;
    ids?: Guid[];
    owners?: Guid[];
    profiles?: BulkRestockProfile[];
    reminders?: BulkReminderRow[];
    roles?: CharacterRole[];
    wanted?: BulkWantedRow[];
    workspaceId?: Guid;
}

export class ApplyBulkEdit extends Command<IApplyBulkEdit> implements IApplyBulkEdit {
    static readonly sliceLocation = new ArcSliceLocation('Workspaces', 'Changes', 'BulkEditing');
    static readonly part = new PartIdentity('ForeverAtlas.Workspaces.Changes.BulkEditing.ApplyBulkEdit', 'Workspaces', 'Changes', 'BulkEditing');
    readonly route = '/api/workspaces/changes/bulk-editing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('action', Number, false),
        new PropertyDescriptor('characterId', Guid, true),
        new PropertyDescriptor('ids', Array, true),
        new PropertyDescriptor('owners', Array, true),
        new PropertyDescriptor('profiles', Array, true),
        new PropertyDescriptor('reminders', Array, true),
        new PropertyDescriptor('roles', Array, true),
        new PropertyDescriptor('wanted', Array, true),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    #action?: BulkEditAction;
    #characterId?: Guid;
    #ids?: Guid[];
    #owners?: Guid[];
    #profiles?: BulkRestockProfile[];
    #reminders?: BulkReminderRow[];
    #roles?: CharacterRole[];
    #wanted?: BulkWantedRow[];
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    get action(): BulkEditAction | undefined { return this.#action; }
    set action(value: BulkEditAction | undefined) {
        this.#action = value;
        this.propertyChanged('action');
    }

    get characterId(): Guid | undefined { return this.#characterId; }
    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }

    get ids(): Guid[] | undefined { return this.#ids; }
    set ids(value: Guid[] | undefined) {
        this.#ids = value;
        this.propertyChanged('ids');
    }

    get owners(): Guid[] | undefined { return this.#owners; }
    set owners(value: Guid[] | undefined) {
        this.#owners = value;
        this.propertyChanged('owners');
    }

    get profiles(): BulkRestockProfile[] | undefined { return this.#profiles; }
    set profiles(value: BulkRestockProfile[] | undefined) {
        this.#profiles = value;
        this.propertyChanged('profiles');
    }

    get reminders(): BulkReminderRow[] | undefined { return this.#reminders; }
    set reminders(value: BulkReminderRow[] | undefined) {
        this.#reminders = value;
        this.propertyChanged('reminders');
    }

    get roles(): CharacterRole[] | undefined { return this.#roles; }
    set roles(value: CharacterRole[] | undefined) {
        this.#roles = value;
        this.propertyChanged('roles');
    }

    get wanted(): BulkWantedRow[] | undefined { return this.#wanted; }
    set wanted(value: BulkWantedRow[] | undefined) {
        this.#wanted = value;
        this.propertyChanged('wanted');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: IApplyBulkEdit): [ApplyBulkEdit, SetCommandValues<IApplyBulkEdit>, ClearCommandValues] {
        return useCommand<ApplyBulkEdit, IApplyBulkEdit>(ApplyBulkEdit, initialValues);
    }
}
