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
import { MatSlideToggleModule } from '@angular/material/slide-toggle';

import { StockService } from '../../../../services/stock.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { PagedQuery } from '../../../../shared/models/paged-query';
import { StockBalanceDTO } from '../../../../models/stock/stock';
import { LookupService } from '../../../../services/lookup.service';
import { LookupType } from '../../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';

@Component({
  selector: 'app-stock-balances',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './stock-balances.html',
  styleUrl: './stock-balances.css'
})
export class StockBalances implements OnInit {

  readonly columns = ['sku', 'product', 'warehouse', 'onHand', 'minimum', 'history'];

  searchText = '';
  warehouseId: number | null = null;
  warehouses: LookupDTO[] = [];
  categoryId: number | null = null;
  categories: LookupDTO[] = [];
  isLowStock = false;

  items: StockBalanceDTO[] = [];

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
    this.isLowStock = this.route.snapshot.queryParamMap.get('lowStock') === 'true';

    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => { if (res.success) this.warehouses = res.result; });
    this.lookupService.getLookupValues(LookupType.ProductCategories).subscribe(res => { if (res.success) this.categories = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      warehouseId: this.warehouseId,
      categoryId: this.categoryId,
      isLowStock: this.isLowStock || null,
    };

    this.stockService.getBalances(query).subscribe({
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
