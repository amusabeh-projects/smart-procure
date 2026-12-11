import { Component, OnInit, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { Branch, Role, RoleGrant } from '../../core/api/models';
import { ErrorMessages } from '../../core/errors/error-messages.service';
import { GrantsEditor, grantsComplete } from './grants-editor';
import { MembersApi } from './members.api';

/** Invite one person (members page dialog and wizard step 5). */
@Component({
  selector: 'sp-invite-form',
  imports: [ReactiveFormsModule, TranslatePipe, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, GrantsEditor],
  template: `
    @if (error()) { <p class="sp-form-error" role="alert" data-testid="invite-error">{{ error() }}</p> }
    <form [formGroup]="form" (ngSubmit)="invite()" class="sp-stack">
      <div class="sp-row">
        <mat-form-field>
          <mat-label>{{ 'fields.email' | translate }}</mat-label>
          <input matInput type="email" formControlName="email" data-testid="invite-email" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'fields.displayName' | translate }}</mat-label>
          <input matInput formControlName="displayName" data-testid="invite-name" />
        </mat-form-field>
      </div>
      <sp-grants-editor [(grants)]="grants" [roles]="roles()" [branches]="branches()" />
      <mat-form-field>
        <mat-label>{{ 'members.defaultBranch' | translate }}</mat-label>
        <mat-select formControlName="defaultBranchId">
          <mat-option [value]="null">—</mat-option>
          @for (branch of branches(); track branch.id) {
            <mat-option [value]="branch.id">{{ branch.name }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
      <button mat-flat-button type="submit" [disabled]="form.invalid || !complete() || busy()" data-testid="send-invite">
        {{ 'members.sendInvite' | translate }}
      </button>
    </form>
  `,
})
export class InviteForm implements OnInit {
  readonly invited = output<string>();
  private readonly api = inject(MembersApi);
  private readonly errors = inject(ErrorMessages);
  protected readonly roles = signal<Role[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly grants = signal<RoleGrant[]>([{ roleId: '', scopeType: 'Organization', scopeId: null }]);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    displayName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    defaultBranchId: new FormControl<string | null>(null),
  });

  async ngOnInit(): Promise<void> {
    const [roles, branches] = await Promise.all([firstValueFrom(this.api.roles()), firstValueFrom(this.api.branches())]);
    this.roles.set(roles);
    this.branches.set(branches);
  }

  protected complete(): boolean {
    return grantsComplete(this.grants());
  }

  protected async invite(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const value = this.form.getRawValue();
      const { id } = await firstValueFrom(this.api.invite({ ...value, email: value.email.trim(), roles: this.grants(), managerId: null }));
      this.form.reset();
      this.grants.set([{ roleId: '', scopeType: 'Organization', scopeId: null }]);
      this.invited.emit(id);
    } catch (e) {
      this.error.set(this.errors.of(e));
    } finally {
      this.busy.set(false);
    }
  }
}
