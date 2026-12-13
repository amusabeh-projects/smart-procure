import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { debounceTime, firstValueFrom } from 'rxjs';
import { Branch, Member, MemberStatus, Role } from '../../core/api/models';
import { Permissions } from '../../core/api/reference';
import { HasPermissionDirective } from '../../core/auth/has-permission.directive';
import { SessionService } from '../../core/session/session.service';
import { ConfirmData, ConfirmDialog } from '../../core/ui/confirm-dialog';
import { InviteDialog, RolesDialog, RolesDialogData } from './dialogs';
import { MembersApi } from './members.api';

@Component({
  selector: 'sp-members-page',
  imports: [
    ReactiveFormsModule, TranslatePipe, HasPermissionDirective, MatTableModule, MatButtonModule, MatIconModule, MatMenuModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatChipsModule, MatTooltipModule,
  ],
  template: `
    <div class="sp-page">
      <div class="sp-page-header">
        <h1>{{ 'members.title' | translate }}</h1>
        <button mat-flat-button type="button" *hasPermission="P.userManage" (click)="invite()" data-testid="invite">
          <mat-icon>person_add</mat-icon>{{ 'members.invite' | translate }}
        </button>
      </div>

      <div class="sp-row">
        <mat-form-field>
          <mat-label>{{ 'common.search' | translate }}</mat-label>
          <input matInput [formControl]="search" />
          <mat-icon matSuffix>search</mat-icon>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ 'members.status' | translate }}</mat-label>
          <mat-select [formControl]="status">
            <mat-option [value]="null">{{ 'common.all' | translate }}</mat-option>
            @for (s of statuses; track s) { <mat-option [value]="s">{{ 'status.' + s | translate }}</mat-option> }
          </mat-select>
        </mat-form-field>
      </div>

      <table mat-table [dataSource]="members()" class="table" data-testid="members-table">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef>{{ 'members.name' | translate }}</th>
          <td mat-cell *matCellDef="let m">
            {{ m.displayName }}
            @if (m.isOwner) { <span class="badge">{{ 'members.owner' | translate }}</span> }
            <div class="sp-muted small">{{ m.email }}</div>
          </td>
        </ng-container>
        <ng-container matColumnDef="roles">
          <th mat-header-cell *matHeaderCellDef>{{ 'members.roles' | translate }}</th>
          <td mat-cell *matCellDef="let m">
            <mat-chip-set>
              @for (r of m.roles; track r.roleId + r.scopeId) {
                <mat-chip>{{ r.name }} · {{ scopeLabel(r.scopeType, r.scopeId) }}</mat-chip>
              }
            </mat-chip-set>
          </td>
        </ng-container>
        <ng-container matColumnDef="status">
          <th mat-header-cell *matHeaderCellDef>{{ 'members.status' | translate }}</th>
          <td mat-cell *matCellDef="let m">
            <span class="status" [class]="m.status" [attr.data-testid]="'status-' + m.email">{{ 'status.' + m.status | translate }}</span>
            @if (m.mfaEnabled) { <mat-icon class="mfa" [matTooltip]="'members.mfaOn' | translate">verified_user</mat-icon> }
          </td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let m">
            <ng-container *hasPermission="[P.userManage, P.roleManage]">
              <button mat-icon-button type="button" [matMenuTriggerFor]="actions" [attr.aria-label]="'common.actions' | translate">
                <mat-icon>more_vert</mat-icon>
              </button>
              <mat-menu #actions="matMenu">
                <button mat-menu-item type="button" *hasPermission="P.roleManage" (click)="editRoles(m)" [disabled]="m.status === 'Disabled'">
                  <mat-icon>badge</mat-icon><span>{{ 'members.editRoles' | translate }}</span>
                </button>
                <ng-container *hasPermission="P.userManage">
                  @if (m.status === 'Invited') {
                    <button mat-menu-item type="button" (click)="resend(m)"><mat-icon>forward_to_inbox</mat-icon><span>{{ 'members.resend' | translate }}</span></button>
                  }
                  @if (m.status === 'Disabled') {
                    <button mat-menu-item type="button" (click)="enable(m)"><mat-icon>person_check</mat-icon><span>{{ 'members.enable' | translate }}</span></button>
                  } @else if (m.id !== myMembershipId()) {
                    <button mat-menu-item type="button" (click)="disable(m)">
                      <mat-icon>person_off</mat-icon><span>{{ (m.status === 'Invited' ? 'members.revoke' : 'members.disable') | translate }}</span>
                    </button>
                  }
                  @if (iAmOwner() && !m.isOwner && m.status === 'Active') {
                    <button mat-menu-item type="button" (click)="makeOwner(m)"><mat-icon>workspace_premium</mat-icon><span>{{ 'members.makeOwner' | translate }}</span></button>
                  }
                </ng-container>
              </mat-menu>
            </ng-container>
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
      @if (!members().length) { <p class="sp-muted">{{ 'members.none' | translate }}</p> }
    </div>
  `,
  styles: `
    .table { background: var(--mat-sys-surface); border-radius: 12px; overflow: hidden; }
    .small { font: var(--mat-sys-body-small); }
    .badge { margin-inline-start: 8px; padding: 2px 8px; border-radius: 10px; font: var(--mat-sys-label-small);
      background: var(--mat-sys-tertiary-container); color: var(--mat-sys-on-tertiary-container); }
    .status { padding: 2px 10px; border-radius: 10px; font: var(--mat-sys-label-medium); }
    .Active { background: var(--mat-sys-primary-container); color: var(--mat-sys-on-primary-container); }
    .Invited { background: var(--mat-sys-secondary-container); color: var(--mat-sys-on-secondary-container); }
    .Disabled { background: var(--mat-sys-surface-container-highest); color: var(--mat-sys-on-surface-variant); }
    .mfa { vertical-align: middle; margin-inline-start: 6px; font-size: 18px; color: var(--mat-sys-primary); }
  `,
})
export class MembersPage implements OnInit {
  protected readonly P = Permissions;
  protected readonly statuses: MemberStatus[] = ['Active', 'Invited', 'Disabled'];
  protected readonly columns = ['name', 'roles', 'status', 'actions'];
  private readonly api = inject(MembersApi);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);
  private readonly session = inject(SessionService);

  protected readonly members = signal<Member[]>([]);
  private readonly roles = signal<Role[]>([]);
  private readonly branches = signal<Branch[]>([]);
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<MemberStatus | null>(null);
  protected readonly myMembershipId = computed(() => this.session.organization()?.membershipId ?? null);
  protected readonly iAmOwner = computed(() => this.members().some((m) => m.id === this.myMembershipId() && m.isOwner));

  async ngOnInit(): Promise<void> {
    this.search.valueChanges.pipe(debounceTime(300)).subscribe(() => void this.load());
    this.status.valueChanges.subscribe(() => void this.load());
    const [roles, branches] = await Promise.all([firstValueFrom(this.api.roles()), firstValueFrom(this.api.branches())]);
    this.roles.set(roles);
    this.branches.set(branches);
    await this.load();
  }

  protected scopeLabel(scope: string, scopeId: string | null): string {
    if (scope === 'Branch') return this.branches().find((b) => b.id === scopeId)?.name ?? this.translate.instant('scopes.Branch');
    return this.translate.instant(`scopes.${scope}`);
  }

  protected async invite(): Promise<void> {
    const sent = await firstValueFrom(this.dialog.open(InviteDialog, { width: '640px', maxWidth: '95vw' }).afterClosed());
    if (sent) {
      this.toast('members.invited');
      await this.load();
    }
  }

  protected async editRoles(member: Member): Promise<void> {
    const data: RolesDialogData = { member, roles: this.roles(), branches: this.branches() };
    const saved = await firstValueFrom(this.dialog.open(RolesDialog, { data, width: '640px', maxWidth: '95vw' }).afterClosed());
    if (saved) {
      this.toast('members.rolesSaved');
      await this.load();
    }
  }

  protected async resend(member: Member): Promise<void> {
    await firstValueFrom(this.api.resend(member.id));
    this.toast('members.resent');
  }

  protected async disable(member: Member): Promise<void> {
    const key = member.status === 'Invited' ? 'revoke' : 'disable';
    if (!(await this.confirm({ title: `members.${key}Title`, message: `members.${key}Text`, confirm: `members.${key}`, params: { name: member.displayName } }))) return;
    await firstValueFrom(this.api.disable(member.id));
    await this.load();
  }

  protected async enable(member: Member): Promise<void> {
    await firstValueFrom(this.api.enable(member.id));
    await this.load();
  }

  protected async makeOwner(member: Member): Promise<void> {
    if (!(await this.confirm({ title: 'members.makeOwnerTitle', message: 'members.makeOwnerText', confirm: 'members.makeOwner', params: { name: member.displayName } }))) return;
    await firstValueFrom(this.api.makeOwner(member.id, false));
    await this.load();
  }

  private async load(): Promise<void> {
    this.members.set(await firstValueFrom(this.api.list(this.status.value, this.search.value)));
  }

  private confirm(data: ConfirmData): Promise<boolean> {
    return firstValueFrom(this.dialog.open(ConfirmDialog, { data }).afterClosed()).then((r) => r === true);
  }

  private toast(key: string): void {
    this.snackBar.open(this.translate.instant(key), undefined, { duration: 4000 });
  }
}
