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

import { GoodsReceiptService } from '../../../services/goods-receipt.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { GoodsReceiptDTO } from '../../../models/goods-receipt/goods-receipt';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';

@Component({
  selector: 'app-goods-receipts',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, TranslatePipe],
  templateUrl: './goods-receipts.html',
  styleUrl: './goods-receipts.css'
})
export class GoodsReceipts implements OnInit {

  readonly columns = ['number', 'order', 'supplier', 'warehouse', 'received', 'by', 'actions'];

  searchText = '';
  warehouseId: number | null = null;
  warehouses: LookupDTO[] = [];

  items: GoodsReceiptDTO[] = [];

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private goodsReceiptService: GoodsReceiptService,
    private toast: ToastService,
    private lookupService: LookupService
  ) { }

  ngOnInit(): void {


    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => { if (res.success) this.warehouses = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      warehouseId: this.warehouseId,
    };

    this.goodsReceiptService.getAll(query).subscribe({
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
