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

import { PurchaseRequestService } from '../../../services/purchase-request.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { PurchaseRequestDTO } from '../../../models/purchase-request/purchase-request';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { AuthService } from '../../../services/auth.service';
import { UserRoles } from '../../../models/enum/user-roles';

@Component({
  selector: 'app-purchase-requests',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, MatSlideToggleModule, TranslatePipe],
  templateUrl: './purchase-requests.html',
  styleUrl: './purchase-requests.css'
})
export class PurchaseRequests implements OnInit {

  readonly columns = ['number', 'requester', 'branch', 'priority', 'needed', 'total', 'status', 'actions'];

  searchText = '';
  statusId: number | null = null;
  statuses: LookupDTO[] = [];
  branchId: number | null = null;
  branches: LookupDTO[] = [];
  isMine = false;

  items: PurchaseRequestDTO[] = [];
  isRequesterOnly = false;

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private purchaseRequestService: PurchaseRequestService,
    private toast: ToastService,
    private lookupService: LookupService,
    private authService: AuthService,
    private route: ActivatedRoute
  ) { }

  ngOnInit(): void {
    const statusIdParam = this.route.snapshot.queryParamMap.get('statusId');
    if (statusIdParam) this.statusId = Number(statusIdParam);
    this.isMine = this.route.snapshot.queryParamMap.get('mine') === 'true';
    this.isRequesterOnly = this.authService.hasRole(UserRoles.Requester);
    this.lookupService.getLookupValues(LookupType.RequestStatuses).subscribe(res => { if (res.success) this.statuses = res.result; });
    this.lookupService.getLookupValues(LookupType.Branches).subscribe(res => { if (res.success) this.branches = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      statusId: this.statusId,
      branchId: this.branchId,
      isMine: this.isMine || null,
    };

    this.purchaseRequestService.getAll(query).subscribe({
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
    return ({ 1: 'pending', 2: 'attention', 3: 'good', 4: 'bad', 5: '', 6: 'good' } as Record<number, string>)[statusId] ?? '';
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
