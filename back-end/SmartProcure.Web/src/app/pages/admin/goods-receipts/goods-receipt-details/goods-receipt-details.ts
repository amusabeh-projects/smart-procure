import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';

import { GoodsReceiptService } from '../../../../services/goods-receipt.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { GoodsReceiptDTO } from '../../../../models/goods-receipt/goods-receipt';

@Component({
  selector: 'app-goods-receipt-details',
  standalone: true,
  imports: [CommonModule, RouterModule, MatButtonModule, MatIconModule, MatTableModule, TranslatePipe],
  templateUrl: './goods-receipt-details.html',
  styleUrl: './goods-receipt-details.css'
})
export class GoodsReceiptDetails implements OnInit {

  readonly lineColumns = ['product', 'quantity'];

  receipt: GoodsReceiptDTO | null = null;

  constructor(
    private route: ActivatedRoute,
    private goodsReceiptService: GoodsReceiptService,
    private toast: ToastService
  ) { }

  ngOnInit(): void {
    this.goodsReceiptService.getById(Number(this.route.snapshot.paramMap.get('id'))).subscribe({
      next: (res) => {
        if (res.success) this.receipt = res.result;
        else this.toast.error(res.message || '');
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }
}
