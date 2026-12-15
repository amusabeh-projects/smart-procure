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

import { UnitOfMeasureService } from '../../../../services/unit-of-measure.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';

@Component({
  selector: 'app-unit-of-measure-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './unit-of-measure-form.html',
  styleUrl: './unit-of-measure-form.css'
})
export class UnitOfMeasureForm implements OnInit {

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
    isActive: true
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private unitOfMeasureService: UnitOfMeasureService,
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
    this.unitOfMeasureService.getById(this.id!).subscribe({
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
      ? this.unitOfMeasureService.update(payload)
      : this.unitOfMeasureService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/units-of-measure']);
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
