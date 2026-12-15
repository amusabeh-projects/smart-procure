import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';

import { StockAdjustmentService } from '../../../../services/stock-adjustment.service';
import { LookupService } from '../../../../services/lookup.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';

@Component({
  selector: 'app-stock-adjustment-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatTableModule, TranslatePipe],
  templateUrl: './stock-adjustment-form.html',
  styleUrl: './stock-adjustment-form.css'
})
export class StockAdjustmentForm implements OnInit {

  readonly lineColumns = ['product', 'change', 'remove'];

  warehouses: LookupDTO[] = [];
  reasons: LookupDTO[] = [];
  products: LookupDTO[] = [];

  busy = false;
  error = '';

  model: any = {
    warehouseId: null,
    reasonId: null,
    notes: '',
    lines: [{ productId: null, quantityChange: 0 }] as any[]
  };

  constructor(
    private router: Router,
    private stockAdjustmentService: StockAdjustmentService,
    private lookupService: LookupService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit() {
    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => {
      if (res.success) {
        this.warehouses = res.result;
        if (this.warehouses.length === 1) this.model.warehouseId = this.warehouses[0].id;
      }
    });
    this.lookupService.getLookupValues(LookupType.AdjustmentReasons).subscribe(res => { if (res.success) this.reasons = res.result; });
    this.lookupService.getLookupValues(LookupType.Products).subscribe(res => { if (res.success) this.products = res.result; });
  }

  addLine() {
    this.model.lines = [...this.model.lines, { productId: null, quantityChange: 0 }];
  }

  removeLine(index: number) {
    this.model.lines = this.model.lines.filter((_: any, i: number) => i !== index);
  }

  save() {
    this.error = '';
    const lines = this.model.lines.filter((l: any) => l.productId && Number(l.quantityChange) !== 0);

    if (!this.model.warehouseId || !this.model.reasonId || lines.length === 0) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload: any = {
      id: 0,
      warehouseId: this.model.warehouseId,
      reasonId: this.model.reasonId,
      notes: this.model.notes || null,
      lines: lines.map((l: any) => ({ productId: l.productId, quantityChange: Number(l.quantityChange) }))
    };

    this.busy = true;
    this.stockAdjustmentService.create(payload).subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/stock-adjustments/details', res.result.id]);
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
