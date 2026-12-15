import { Component, OnInit, output } from '@angular/core';
import { RouterModule } from '@angular/router';
import { MatListModule } from '@angular/material/list';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { AuthService } from '../../../services/auth.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { UserRoles } from '../../../models/enum/user-roles';

interface NavItem {
  path: string;
  label: string;
  icon: string;
  /** Shown only to these roles; everyone when empty. */
  roles?: number[];
  exact?: boolean;
  group: 'main' | 'settings';
}

const ADMINS = [UserRoles.Owner, UserRoles.Admin];
const BUYERS = [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser];
const STOCK = [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser, UserRoles.Storekeeper];
const RECEIVERS = [UserRoles.Owner, UserRoles.Admin, UserRoles.Storekeeper];

/** The side navigation, filtered by the signed-in user's role. */
const NAV: readonly NavItem[] = [
  { path: '/admin/dashboard', label: 'nav.home', icon: 'home', exact: true, group: 'main' },
  { path: '/admin/purchase-requests', label: 'nav.requests', icon: 'assignment', group: 'main' },
  { path: '/admin/purchase-orders', label: 'nav.purchaseOrders', icon: 'receipt_long', roles: STOCK, group: 'main' },
  { path: '/admin/goods-receipts', label: 'nav.goodsReceipts', icon: 'move_to_inbox', roles: STOCK, group: 'main' },
  { path: '/admin/stock/balances', label: 'nav.inventory', icon: 'warehouse', roles: STOCK, group: 'main' },
  { path: '/admin/stock/transactions', label: 'nav.stockMovements', icon: 'swap_horiz', roles: STOCK, group: 'main' },
  { path: '/admin/stock-adjustments', label: 'nav.stockAdjustments', icon: 'tune', roles: RECEIVERS, group: 'main' },
  { path: '/admin/products', label: 'nav.catalog', icon: 'inventory_2', roles: STOCK, group: 'main' },
  { path: '/admin/suppliers', label: 'nav.suppliers', icon: 'local_shipping', roles: BUYERS, group: 'main' },
  { path: '/admin/organization', label: 'nav.organization', icon: 'apartment', roles: ADMINS, group: 'settings' },
  { path: '/admin/branches', label: 'nav.branches', icon: 'storefront', roles: ADMINS, group: 'settings' },
  { path: '/admin/warehouses', label: 'nav.warehouses', icon: 'warehouse', roles: ADMINS, group: 'settings' },
  { path: '/admin/departments', label: 'nav.departments', icon: 'groups', roles: ADMINS, group: 'settings' },
  { path: '/admin/product-categories', label: 'nav.categories', icon: 'category', roles: BUYERS, group: 'settings' },
  { path: '/admin/units-of-measure', label: 'nav.units', icon: 'straighten', roles: BUYERS, group: 'settings' },
  { path: '/admin/users', label: 'nav.members', icon: 'group', roles: ADMINS, group: 'settings' },
];

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterModule, MatListModule, MatIconModule, MatDividerModule, TranslatePipe],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css'
})
export class Sidebar implements OnInit {
  readonly navigated = output<void>();

  mainItems: NavItem[] = [];
  settingsItems: NavItem[] = [];

  constructor(private authService: AuthService) {}

  ngOnInit(): void {
    const visible = NAV.filter(i => !i.roles || this.authService.hasRole(...i.roles));
    this.mainItems = visible.filter(i => i.group === 'main');
    this.settingsItems = visible.filter(i => i.group === 'settings');
  }
}
