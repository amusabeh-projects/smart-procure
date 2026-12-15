import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatSelectModule } from '@angular/material/select';

import { StockAdjustmentService } from '../../../services/stock-adjustment.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { StockAdjustmentDTO } from '../../../models/stock-adjustment/stock-adjustment';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';

@Component({
  selector: 'app-stock-adjustments',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, TranslatePipe],
  templateUrl: './stock-adjustments.html',
  styleUrl: './stock-adjustments.css'
})
export class StockAdjustments implements OnInit {

  readonly columns = ['number', 'warehouse', 'reason', 'date', 'by', 'actions'];

  searchText = '';
  warehouseId: number | null = null;
  warehouses: LookupDTO[] = [];
  reasonId: number | null = null;
  reasons: LookupDTO[] = [];

  items: StockAdjustmentDTO[] = [];

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private stockAdjustmentService: StockAdjustmentService,
    private toast: ToastService,
    private lookupService: LookupService
  ) { }

  ngOnInit(): void {


    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => { if (res.success) this.warehouses = res.result; });
    this.lookupService.getLookupValues(LookupType.AdjustmentReasons).subscribe(res => { if (res.success) this.reasons = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      warehouseId: this.warehouseId,
      statusId: this.reasonId,
    };

    this.stockAdjustmentService.getAll(query).subscribe({
      next: (res) => {
        if (res.success) {
          this.items = res.result.records;
          this.totalCount = res.result.count ?? 0;
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  filter() {
    this.currentPage = 1;
    this.loadItems();
  }

  onPage(event: PageEvent) {
    this.currentPage = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadItems();
  }
}
