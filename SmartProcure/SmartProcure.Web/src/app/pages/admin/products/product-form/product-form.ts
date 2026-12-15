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

import { ProductService } from '../../../../services/product.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupService } from '../../../../services/lookup.service';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';

@Component({
  selector: 'app-product-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatSelectModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './product-form.html',
  styleUrl: './product-form.css'
})
export class ProductForm implements OnInit {

  // ================= LOOKUPS =================
  productCategories: LookupDTO[] = [];
  unitsOfMeasure: LookupDTO[] = [];

  // ================= STATE =================
  isEdit = false;
  id: number | null = null;
  busy = false;
  error = '';

  // ================= MODEL =================
  model: any = {
    sku: '',
    name: '',
    nameAr: '',
    description: '',
    barcode: '',
    categoryId: null,
    unitOfMeasureId: null,
    minimumStock: 0,
    reorderQuantity: 0,
    lastPurchasePrice: 0,
    isActive: true
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private productService: ProductService,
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
    this.lookupService.getLookupValues(LookupType.ProductCategories)
      .subscribe(res => { if (res.success) this.productCategories = res.result; });
    this.lookupService.getLookupValues(LookupType.UnitsOfMeasure)
      .subscribe(res => { if (res.success) this.unitsOfMeasure = res.result; });
  }

  loadById() {
    this.productService.getById(this.id!).subscribe({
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

    if (!this.model.sku || !this.model.name || !this.model.categoryId || !this.model.unitOfMeasureId) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload = { ...this.model, id: this.id ?? 0 };

    const request = this.isEdit
      ? this.productService.update(payload)
      : this.productService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/products']);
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
