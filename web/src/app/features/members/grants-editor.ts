import { Component, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { Branch, Role, RoleGrant, ScopeType } from '../../core/api/models';

/** Roles with a scope each: the whole organization, one branch, or only their own records. */
@Component({
  selector: 'sp-grants-editor',
  imports: [MatFormFieldModule, MatSelectModule, MatButtonModule, MatIconModule, TranslatePipe],
  template: `
    @for (grant of grants(); track $index; let i = $index) {
      <div class="sp-row">
        <mat-form-field>
          <mat-label>{{ 'members.role' | translate }}</mat-label>
          <mat-select [value]="grant.roleId" (selectionChange)="patch(i, { roleId: $event.value })" [attr.data-testid]="'role-' + i">
            @for (role of assignable(); track role.id) {
              <mat-option [value]="role.id">{{ role.name }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'members.scope' | translate }}</mat-label>
          <mat-select [value]="grant.scopeType" (selectionChange)="patch(i, { scopeType: $event.value, scopeId: null })">
            @for (scope of scopes; track scope) {
              <mat-option [value]="scope">{{ 'scopes.' + scope | translate }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        @if (grant.scopeType === 'Branch') {
          <mat-form-field>
            <mat-label>{{ 'members.branch' | translate }}</mat-label>
            <mat-select [value]="grant.scopeId" (selectionChange)="patch(i, { scopeId: $event.value })">
              @for (branch of branches(); track branch.id) {
                <mat-option [value]="branch.id">{{ branch.name }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
        }
        @if (grants().length > 1) {
          <button mat-icon-button type="button" (click)="remove(i)" [attr.aria-label]="'common.remove' | translate">
            <mat-icon>close</mat-icon>
          </button>
        }
      </div>
    }
    <button mat-button type="button" (click)="add()"><mat-icon>add</mat-icon>{{ 'members.addRole' | translate }}</button>
  `,
})
export class GrantsEditor {
  readonly grants = model<RoleGrant[]>([]);
  readonly roles = input<Role[]>([]);
  readonly branches = input<Branch[]>([]);
  protected readonly scopes: ScopeType[] = ['Organization', 'Branch', 'Own'];

  /** The Owner role is never given here (ownership moves only through "Make owner"). */
  protected assignable(): Role[] {
    return this.roles().filter((r) => !r.isOwner);
  }

  protected patch(index: number, change: Partial<RoleGrant>): void {
    this.grants.update((list) => list.map((g, i) => (i === index ? { ...g, ...change } : g)));
  }

  protected add(): void {
    this.grants.update((list) => [...list, { roleId: '', scopeType: 'Organization', scopeId: null }]);
  }

  protected remove(index: number): void {
    this.grants.update((list) => list.filter((_, i) => i !== index));
  }
}

/** Every grant has a role, and a branch when its scope is Branch. */
export function grantsComplete(grants: RoleGrant[]): boolean {
  return grants.length > 0 && grants.every((g) => g.roleId && (g.scopeType !== 'Branch' || g.scopeId));
}
