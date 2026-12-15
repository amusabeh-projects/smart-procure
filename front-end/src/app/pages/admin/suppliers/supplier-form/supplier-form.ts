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

import { SupplierService } from '../../../../services/supplier.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupService } from '../../../../services/lookup.service';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';

@Component({
  selector: 'app-supplier-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatSelectModule, TranslatePipe],
  templateUrl: './supplier-form.html',
  styleUrl: './supplier-form.css'
})
export class SupplierForm implements OnInit {

  // ================= LOOKUPS =================
  countries: LookupDTO[] = [];
  paymentTerms: LookupDTO[] = [];
  supplierStatuses: LookupDTO[] = [];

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
    contactPerson: '',
    email: '',
    phone: '',
    taxNumber: '',
    address: '',
    countryId: null,
    paymentTermId: null,
    statusId: 1,
    notes: ''
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private supplierService: SupplierService,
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
    this.lookupService.getLookupValues(LookupType.Countries)
      .subscribe(res => { if (res.success) this.countries = res.result; });
    this.lookupService.getLookupValues(LookupType.PaymentTerms)
      .subscribe(res => { if (res.success) this.paymentTerms = res.result; });
    this.lookupService.getLookupValues(LookupType.SupplierStatuses)
      .subscribe(res => { if (res.success) this.supplierStatuses = res.result; });
  }

  loadById() {
    this.supplierService.getById(this.id!).subscribe({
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

    if (!this.model.code || !this.model.name || !this.model.statusId) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload = { ...this.model, id: this.id ?? 0 };

    const request = this.isEdit
      ? this.supplierService.update(payload)
      : this.supplierService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/suppliers']);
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
