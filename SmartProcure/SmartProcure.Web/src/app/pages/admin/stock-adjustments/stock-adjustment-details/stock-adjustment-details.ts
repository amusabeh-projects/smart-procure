import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';

import { StockAdjustmentService } from '../../../../services/stock-adjustment.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { StockAdjustmentDTO } from '../../../../models/stock-adjustment/stock-adjustment';

@Component({
  selector: 'app-stock-adjustment-details',
  standalone: true,
  imports: [CommonModule, RouterModule, MatButtonModule, MatIconModule, MatTableModule, TranslatePipe],
  templateUrl: './stock-adjustment-details.html',
  styleUrl: './stock-adjustment-details.css'
})
export class StockAdjustmentDetails implements OnInit {

  readonly lineColumns = ['product', 'quantity'];

  adjustment: StockAdjustmentDTO | null = null;

  constructor(
    private route: ActivatedRoute,
    private stockAdjustmentService: StockAdjustmentService,
    private toast: ToastService
  ) { }

  ngOnInit(): void {
    this.stockAdjustmentService.getById(Number(this.route.snapshot.paramMap.get('id'))).subscribe({
      next: (res) => {
        if (res.success) this.adjustment = res.result;
        else this.toast.error(res.message || '');
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }
}
