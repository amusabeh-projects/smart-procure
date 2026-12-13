import { Component, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { Branch, Member, Role, RoleGrant } from '../../core/api/models';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { GrantsEditor, grantsComplete } from './grants-editor';
import { InviteForm } from './invite-form';
import { MembersApi } from './members.api';

@Component({
  selector: 'sp-invite-dialog',
  imports: [MatDialogModule, MatButtonModule, TranslatePipe, InviteForm],
  template: `
    <h2 mat-dialog-title>{{ 'members.inviteTitle' | translate }}</h2>
    <mat-dialog-content><sp-invite-form (invited)="ref.close(true)" /></mat-dialog-content>
    <mat-dialog-actions align="end"><button mat-button mat-dialog-close>{{ 'common.cancel' | translate }}</button></mat-dialog-actions>
  `,
})
export class InviteDialog {
  protected readonly ref = inject(MatDialogRef<InviteDialog, boolean>);
}

export interface RolesDialogData {
  member: Member;
  roles: Role[];
  branches: Branch[];
}

/** Replaces a member's roles. Their next request picks the change up (the API bumps their permissions version). */
@Component({
  selector: 'sp-roles-dialog',
  imports: [MatDialogModule, MatButtonModule, TranslatePipe, GrantsEditor],
  template: `
    <h2 mat-dialog-title>{{ 'members.rolesTitle' | translate: { name: data.member.displayName } }}</h2>
    <mat-dialog-content>
      @if (error()) { <p class="sp-form-error" role="alert">{{ error() }}</p> }
      <sp-grants-editor [(grants)]="grants" [roles]="data.roles" [branches]="data.branches" />
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>{{ 'common.cancel' | translate }}</button>
      <button mat-flat-button (click)="save()" [disabled]="!complete() || busy()">{{ 'common.save' | translate }}</button>
    </mat-dialog-actions>
  `,
})
export class RolesDialog {
  protected readonly data = inject<RolesDialogData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<RolesDialog, boolean>);
  private readonly api = inject(MembersApi);
  private readonly errors = inject(ErrorMessages);
  private readonly ownerRoles = new Set(this.data.roles.filter((r) => r.isOwner).map((r) => r.id));
  protected readonly grants = signal<RoleGrant[]>(
    this.data.member.roles
      .filter((r) => !this.ownerRoles.has(r.roleId))
      .map((r) => ({ roleId: r.roleId, scopeType: r.scopeType, scopeId: r.scopeId })),
  );
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  protected complete(): boolean {
    return grantsComplete(this.grants()) || (this.data.member.isOwner && this.grants().length === 0);
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await firstValueFrom(this.api.replaceRoles(this.data.member.id, this.grants()));
      this.ref.close(true);
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
