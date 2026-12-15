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

import { PurchaseOrderService } from '../../../services/purchase-order.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { PurchaseOrderDTO } from '../../../models/purchase-order/purchase-order';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { AuthService } from '../../../services/auth.service';
import { UserRoles } from '../../../models/enum/user-roles';

@Component({
  selector: 'app-purchase-orders',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, TranslatePipe],
  templateUrl: './purchase-orders.html',
  styleUrl: './purchase-orders.css'
})
export class PurchaseOrders implements OnInit {

  readonly columns = ['number', 'supplier', 'warehouse', 'date', 'total', 'request', 'status', 'actions'];

  searchText = '';
  statusId: number | null = null;
  statuses: LookupDTO[] = [];
  supplierId: number | null = null;
  suppliers: LookupDTO[] = [];

  items: PurchaseOrderDTO[] = [];
  canCreate = false;

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private purchaseOrderService: PurchaseOrderService,
    private toast: ToastService,
    private lookupService: LookupService,
    private authService: AuthService
  ) { }

  ngOnInit(): void {

    this.canCreate = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser);
    this.lookupService.getLookupValues(LookupType.PurchaseOrderStatuses).subscribe(res => { if (res.success) this.statuses = res.result; });
    this.lookupService.getLookupValues(LookupType.Suppliers).subscribe(res => { if (res.success) this.suppliers = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      statusId: this.statusId,
      supplierId: this.supplierId,
    };

    this.purchaseOrderService.getAll(query).subscribe({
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

  statusClass(statusId: number): string {
    return ({ 1: 'pending', 2: 'attention', 3: 'attention', 4: 'good', 5: '' } as Record<number, string>)[statusId] ?? '';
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
