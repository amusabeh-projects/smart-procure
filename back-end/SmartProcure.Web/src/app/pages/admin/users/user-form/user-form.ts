import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

import { UserService } from '../../../../services/user.service';
import { LookupService } from '../../../../services/lookup.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';
import { UserRoles } from '../../../../models/enum/user-roles';
import { UserStatus } from '../../../../models/enum/user-status-enum';

@Component({
  selector: 'app-user-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, TranslatePipe],
  templateUrl: './user-form.html',
  styleUrl: './user-form.css'
})
export class UserForm implements OnInit {

  // ================= LOOKUPS =================
  roles: LookupDTO[] = [];
  statuses: LookupDTO[] = [];
  branches: LookupDTO[] = [];
  departments: LookupDTO[] = [];

  // ================= STATE =================
  isEdit = false;
  id: number | null = null;
  isOwner = false;
  busy = false;
  error = '';

  // ================= MODEL =================
  model: any = {
    fullName: '',
    email: '',
    password: '',
    phone: '',
    roleId: UserRoles.Requester,
    statusId: UserStatus.Active,
    branchId: null,
    departmentId: null,
    preferredLanguage: 'en'
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private userService: UserService,
    private lookupService: LookupService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');

    this.isEdit = !!id;

    if (this.isEdit) {
      this.id = Number(id);
      this.loadById();
    }

    this.loadLookups();
  }

  loadLookups() {
    this.lookupService.getLookupValues(LookupType.Roles)
      .subscribe(res => {
        // The Owner role is never given here; the owner's own form shows it read-only.
        if (res.success) this.roles = res.result.filter(r => r.id !== UserRoles.Owner || this.isOwner);
      });

    this.lookupService.getLookupValues(LookupType.UserStatuses)
      .subscribe(res => { if (res.success) this.statuses = res.result; });

    this.lookupService.getLookupValues(LookupType.Branches)
      .subscribe(res => { if (res.success) this.branches = res.result; });

    this.lookupService.getLookupValues(LookupType.Departments)
      .subscribe(res => { if (res.success) this.departments = res.result; });
  }

  loadById() {
    this.userService.getById(this.id!).subscribe({
      next: (res) => {
        if (!res.success) {
          this.toast.error(res.message || '');
          return;
        }

        this.model = { ...res.result, password: '' };
        this.isOwner = res.result.roleId === UserRoles.Owner;
        if (this.isOwner) this.loadLookups();
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  save() {
    this.error = '';
    if (!this.model.fullName || !this.model.email || !this.model.roleId || (!this.isEdit && !this.model.password)) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload = { ...this.model, id: this.id ?? 0, password: this.model.password || null };

    const request = this.isEdit
      ? this.userService.update(payload)
      : this.userService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/users']);
        } else {
          this.error = res.message || '';
        }
      },
      error: (err) => {
        this.busy = false;
        this.error = this.toast.getErrorMessage(err);
      }
    });
  }
}
