import { Permissions } from '../../core/api/reference';

export interface NavItem {
  path: string;
  label: string;
  icon: string;
  /** Shown only when this module is enabled for the organization (and in its plan). */
  module?: string;
  /** Shown only to members holding (any of) these permissions. */
  permission?: string;
  exact?: boolean;
  group: 'main' | 'settings';
}

/** The side navigation. Later phases replace the /m/… placeholders with their screens. */
export const NAV: readonly NavItem[] = [
  { path: '/', label: 'nav.home', icon: 'home', exact: true, group: 'main' },
  { path: '/m/catalog', label: 'nav.catalog', icon: 'inventory_2', module: 'Catalog', permission: Permissions.productView, group: 'main' },
  { path: '/m/suppliers', label: 'nav.suppliers', icon: 'local_shipping', module: 'Suppliers', permission: Permissions.supplierView, group: 'main' },
  { path: '/m/requests', label: 'nav.requests', icon: 'assignment', module: 'Procurement', permission: Permissions.requestView, group: 'main' },
  { path: '/m/purchase-orders', label: 'nav.purchaseOrders', icon: 'receipt_long', module: 'Procurement', permission: Permissions.purchaseOrderView, group: 'main' },
  { path: '/m/inventory', label: 'nav.inventory', icon: 'warehouse', module: 'Inventory', permission: Permissions.stockView, group: 'main' },
  { path: '/m/reports', label: 'nav.reports', icon: 'insights', module: 'Reporting', permission: Permissions.reportView, group: 'main' },
  { path: '/members', label: 'nav.members', icon: 'group', permission: Permissions.userView, group: 'settings' },
  { path: '/onboarding', label: 'nav.setup', icon: 'tune', permission: Permissions.settingsManage, group: 'settings' },
];
