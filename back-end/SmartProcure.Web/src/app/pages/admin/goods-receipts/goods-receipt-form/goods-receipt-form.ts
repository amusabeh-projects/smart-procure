import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

import { GoodsReceiptService } from '../../../../services/goods-receipt.service';
import { PurchaseOrderService } from '../../../../services/purchase-order.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { PurchaseOrderDTO } from '../../../../models/purchase-order/purchase-order';

/** Receiving against an issued purchase order: each line defaults to what is still outstanding. */
@Component({
  selector: 'app-goods-receipt-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatTableModule, MatDatepickerModule, TranslatePipe],
  providers: [provideNativeDateAdapter()],
  templateUrl: './goods-receipt-form.html',
  styleUrl: './goods-receipt-form.css'
})
export class GoodsReceiptForm implements OnInit {

  readonly lineColumns = ['product', 'ordered', 'received', 'remaining', 'now'];

  order: PurchaseOrderDTO | null = null;
  busy = false;
  error = '';

  model: any = {
    receivedAt: new Date(),
    notes: '',
    lines: [] as any[]
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private goodsReceiptService: GoodsReceiptService,
    private purchaseOrderService: PurchaseOrderService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit() {
    const purchaseOrderId = Number(this.route.snapshot.queryParamMap.get('purchaseOrderId'));

    this.purchaseOrderService.getById(purchaseOrderId).subscribe({
      next: (res) => {
        if (!res.success) {
          this.toast.error(res.message || '');
          return;
        }

        this.order = res.result;
        this.model.lines = res.result.lines.map(l => ({
          purchaseOrderLineId: l.id,
          productId: l.productId,
          productName: l.productName,
          productSku: l.productSku,
          ordered: l.quantity,
          alreadyReceived: l.receivedQuantity,
          remaining: l.quantity - l.receivedQuantity,
          quantity: l.quantity - l.receivedQuantity
        }));
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  save() {
    this.error = '';
    const lines = this.model.lines.filter((l: any) => Number(l.quantity) > 0);

    if (lines.length === 0) {
      this.error = this.language.translate('receipts.nothingToReceive');
      return;
    }

    if (lines.some((l: any) => Number(l.quantity) > l.remaining)) {
      this.error = this.language.translate('receipts.tooMuch');
      return;
    }

    const date: Date = this.model.receivedAt ?? new Date();
    const payload: any = {
      id: 0,
      purchaseOrderId: this.order!.id,
      warehouseId: this.order!.warehouseId,
      receivedAt: new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().substring(0, 10),
      notes: this.model.notes || null,
      lines: lines.map((l: any) => ({ purchaseOrderLineId: l.purchaseOrderLineId, productId: l.productId, quantity: Number(l.quantity) }))
    };

    this.busy = true;
    this.goodsReceiptService.create(payload).subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/purchase-orders/details', this.order!.id]);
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
