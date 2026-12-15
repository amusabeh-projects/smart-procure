import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, ActivatedRoute } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

import { StockService } from '../../../../services/stock.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { PagedQuery } from '../../../../shared/models/paged-query';
import { StockTransactionDTO } from '../../../../models/stock/stock';
import { LookupService } from '../../../../services/lookup.service';
import { LookupType } from '../../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';

@Component({
  selector: 'app-stock-transactions',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, MatDatepickerModule, TranslatePipe],
  providers: [provideNativeDateAdapter()],
  templateUrl: './stock-transactions.html',
  styleUrl: './stock-transactions.css'
})
export class StockTransactions implements OnInit {

  readonly columns = ['date', 'product', 'warehouse', 'type', 'qty', 'after', 'ref', 'user'];

  searchText = '';
  warehouseId: number | null = null;
  warehouses: LookupDTO[] = [];
  transactionTypeId: number | null = null;
  transactionTypes: LookupDTO[] = [];
  fromDate: Date | null = null;
  toDate: Date | null = null;

  items: StockTransactionDTO[] = [];
  productId: number | null = null;

  currentPage = 1;
  pageSize = 20;
  totalCount = 0;

  constructor(
    private stockService: StockService,
    private toast: ToastService,
    private lookupService: LookupService,
    private route: ActivatedRoute
  ) { }

  ngOnInit(): void {
    const warehouseIdParam = this.route.snapshot.queryParamMap.get('warehouseId');
    if (warehouseIdParam) this.warehouseId = Number(warehouseIdParam);
    const productParam = this.route.snapshot.queryParamMap.get('productId');
    if (productParam) this.productId = Number(productParam);
    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => { if (res.success) this.warehouses = res.result; });
    this.lookupService.getLookupValues(LookupType.TransactionTypes).subscribe(res => { if (res.success) this.transactionTypes = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      productId: this.productId,
      warehouseId: this.warehouseId,
      statusId: this.transactionTypeId,
      fromDate: this.toIsoDate(this.fromDate),
      toDate: this.toIsoDate(this.toDate),
    };

    this.stockService.getTransactions(query).subscribe({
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

  private toIsoDate(date: Date | null): string | null {
    if (!date) return null;
    const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
    return local.toISOString().substring(0, 10);
  }
}
