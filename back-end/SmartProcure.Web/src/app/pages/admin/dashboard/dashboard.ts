import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { DashboardService } from '../../../services/dashboard.service';
import { OrganizationService } from '../../../services/organization.service';
import { AuthService } from '../../../services/auth.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { DashboardSummaryDTO } from '../../../models/dashboard/dashboard-summary';
import { UserRoles } from '../../../models/enum/user-roles';

interface Tile {
  icon: string;
  label: string;
  value: string;
  link: string;
  query?: Record<string, unknown>;
}

/** Home. Until the organization is set up it shows "Finish setting up" above the figures. */
@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, MatCardModule, MatButtonModule, MatIconModule, TranslatePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class Dashboard implements OnInit {

  name = '';
  needsSetup = false;
  canSetUp = false;
  tiles: Tile[] = [];

  constructor(
    private dashboardService: DashboardService,
    private organizationService: OrganizationService,
    private authService: AuthService,
    private toast: ToastService
  ) { }

  ngOnInit(): void {
    this.canSetUp = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin);

    this.organizationService.get().subscribe(res => {
      if (res.success) {
        this.name = res.result.name;
        this.needsSetup = !res.result.isSetupCompleted;
      }
    });

    this.dashboardService.getSummary().subscribe({
      next: (res) => {
        if (res.success) this.tiles = this.buildTiles(res.result);
        else this.toast.error(res.message || '');
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  private buildTiles(s: DashboardSummaryDTO): Tile[] {
    const canApprove = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Approver);
    const canBuy = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser);
    const canSeeStock = canBuy || this.authService.hasRole(UserRoles.Storekeeper);
    const number = (n: number) => new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(n);

    const tiles: Tile[] = [
      { icon: 'assignment', label: 'dashboard.myOpenRequests', value: number(s.myOpenRequests), link: '/admin/purchase-requests', query: { mine: true } }
    ];
    if (canApprove) tiles.push({ icon: 'pending_actions', label: 'dashboard.awaitingApproval', value: number(s.requestsAwaitingApproval), link: '/admin/purchase-requests', query: { statusId: 2 } });
    if (canBuy) tiles.push({ icon: 'task_alt', label: 'dashboard.readyToOrder', value: number(s.approvedRequestsToOrder), link: '/admin/purchase-requests', query: { statusId: 3 } });
    if (canSeeStock) {
      tiles.push({ icon: 'receipt_long', label: 'dashboard.openOrders', value: `${number(s.openPurchaseOrders)} · ${number(s.openOrdersValue)} ${s.currencyCode ?? ''}`, link: '/admin/purchase-orders' });
      tiles.push({ icon: 'warning', label: 'dashboard.lowStock', value: number(s.lowStockItems), link: '/admin/stock/balances', query: { lowStock: true } });
      tiles.push({ icon: 'inventory_2', label: 'dashboard.activeProducts', value: number(s.activeProducts), link: '/admin/products' });
    }
    if (canBuy) tiles.push({ icon: 'local_shipping', label: 'dashboard.activeSuppliers', value: number(s.activeSuppliers), link: '/admin/suppliers' });
    return tiles;
  }
}
