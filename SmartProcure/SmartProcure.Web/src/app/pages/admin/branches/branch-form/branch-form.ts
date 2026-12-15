import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';

import { BranchService } from '../../../../services/branch.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';

@Component({
  selector: 'app-branch-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './branch-form.html',
  styleUrl: './branch-form.css'
})
export class BranchForm implements OnInit {

  // ================= LOOKUPS =================


  // ================= STATE =================
  isEdit = false;
  id: number | null = null;
  busy = false;
  error = '';

  // ================= MODEL =================
  model: any = {
    code: '',
    name: '',
    nameAr: '',
    address: '',
    phone: '',
    isActive: true
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private branchService: BranchService,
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

  }

  loadById() {
    this.branchService.getById(this.id!).subscribe({
      next: (res) => {
        if (!res.success) {
          this.toast.error(res.message || '');
          return;
        }

        this.model = { ...res.result };
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  save() {
    this.error = '';

    if (!this.model.code || !this.model.name) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload = { ...this.model, id: this.id ?? 0 };

    const request = this.isEdit
      ? this.branchService.update(payload)
      : this.branchService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/branches']);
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
