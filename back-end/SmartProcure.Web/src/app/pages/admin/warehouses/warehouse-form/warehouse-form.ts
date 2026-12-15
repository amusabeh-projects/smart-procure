import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';

import { WarehouseService } from '../../../../services/warehouse.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupService } from '../../../../services/lookup.service';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';

@Component({
  selector: 'app-warehouse-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatSelectModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './warehouse-form.html',
  styleUrl: './warehouse-form.css'
})
export class WarehouseForm implements OnInit {

  // ================= LOOKUPS =================
  branches: LookupDTO[] = [];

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
    branchId: null,
    isActive: true
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private warehouseService: WarehouseService,
    private toast: ToastService,
    private language: LanguageService, 
    private lookupService: LookupService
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
    this.lookupService.getLookupValues(LookupType.Branches)
      .subscribe(res => { if (res.success) this.branches = res.result; });
  }

  loadById() {
    this.warehouseService.getById(this.id!).subscribe({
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

    if (!this.model.code || !this.model.name || !this.model.branchId) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload = { ...this.model, id: this.id ?? 0 };

    const request = this.isEdit
      ? this.warehouseService.update(payload)
      : this.warehouseService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/warehouses']);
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
