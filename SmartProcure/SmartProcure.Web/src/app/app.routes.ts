import { Routes } from '@angular/router';
import { Login } from './pages/shared-pages/login/login';
import { Signup } from './pages/shared-pages/signup/signup';
import { AppLayout } from './layout/admin/app-layout/app-layout';
import { PublicLayout } from './layout/user/public-layout/public-layout';
import { Dashboard } from './pages/admin/dashboard/dashboard';
import { Organization } from './pages/admin/organization/organization';
import { Profile } from './pages/admin/profile/profile';
import { Users } from './pages/admin/users/users';
import { UserForm } from './pages/admin/users/user-form/user-form';
import { PurchaseRequests } from './pages/admin/purchase-requests/purchase-requests';
import { PurchaseRequestForm } from './pages/admin/purchase-requests/purchase-request-form/purchase-request-form';
import { PurchaseRequestDetails } from './pages/admin/purchase-requests/purchase-request-details/purchase-request-details';
import { PurchaseOrders } from './pages/admin/purchase-orders/purchase-orders';
import { PurchaseOrderForm } from './pages/admin/purchase-orders/purchase-order-form/purchase-order-form';
import { PurchaseOrderDetails } from './pages/admin/purchase-orders/purchase-order-details/purchase-order-details';
import { GoodsReceipts } from './pages/admin/goods-receipts/goods-receipts';
import { GoodsReceiptForm } from './pages/admin/goods-receipts/goods-receipt-form/goods-receipt-form';
import { GoodsReceiptDetails } from './pages/admin/goods-receipts/goods-receipt-details/goods-receipt-details';
import { StockBalances } from './pages/admin/stock/stock-balances/stock-balances';
import { StockTransactions } from './pages/admin/stock/stock-transactions/stock-transactions';
import { StockAdjustments } from './pages/admin/stock-adjustments/stock-adjustments';
import { StockAdjustmentForm } from './pages/admin/stock-adjustments/stock-adjustment-form/stock-adjustment-form';
import { StockAdjustmentDetails } from './pages/admin/stock-adjustments/stock-adjustment-details/stock-adjustment-details';
import { Branches } from './pages/admin/branches/branches';
import { BranchForm } from './pages/admin/branches/branch-form/branch-form';
import { Warehouses } from './pages/admin/warehouses/warehouses';
import { WarehouseForm } from './pages/admin/warehouses/warehouse-form/warehouse-form';
import { Departments } from './pages/admin/departments/departments';
import { DepartmentForm } from './pages/admin/departments/department-form/department-form';
import { ProductCategories } from './pages/admin/product-categories/product-categories';
import { ProductCategoryForm } from './pages/admin/product-categories/product-category-form/product-category-form';
import { UnitsOfMeasure } from './pages/admin/units-of-measure/units-of-measure';
import { UnitOfMeasureForm } from './pages/admin/units-of-measure/unit-of-measure-form/unit-of-measure-form';
import { Products } from './pages/admin/products/products';
import { ProductForm } from './pages/admin/products/product-form/product-form';
import { Suppliers } from './pages/admin/suppliers/suppliers';
import { SupplierForm } from './pages/admin/suppliers/supplier-form/supplier-form';
import { authGuard } from './core/guards/auth.guard';
import { adminGuard } from './core/guards/admin.guard';
import { roleGuard } from './core/guards/role.guard';
import { UserRoles } from './models/enum/user-roles';

const BUYERS = [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser];
const STOCK = [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser, UserRoles.Storekeeper];
const RECEIVERS = [UserRoles.Owner, UserRoles.Admin, UserRoles.Storekeeper];

export const routes: Routes = [
  // visitor area: one centered card
  {
    path: '',
    component: PublicLayout,
    children: [
      { path: 'login', component: Login },
      { path: 'signup', component: Signup }
    ]
  },

  // Organization area (every signed-in member; pages narrow by role)
  {
    path: 'admin',
    component: AppLayout,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: Dashboard },
      { path: 'profile', component: Profile },
      { path: 'organization', component: Organization, canActivate: [adminGuard] },
      {
        path: 'users',
        canActivate: [adminGuard],
        children: [
          { path: '', component: Users },
          { path: 'create', component: UserForm },
          { path: 'edit/:id', component: UserForm }
        ]
      },
      {
        path: 'purchase-requests',
        children: [
          { path: '', component: PurchaseRequests },
          { path: 'create', component: PurchaseRequestForm },
          { path: 'edit/:id', component: PurchaseRequestForm },
          { path: 'details/:id', component: PurchaseRequestDetails }
        ]
      },
      {
        path: 'purchase-orders',
        canActivate: [roleGuard],
        data: { roles: STOCK },
        children: [
          { path: '', component: PurchaseOrders },
          { path: 'create', component: PurchaseOrderForm, canActivate: [roleGuard], data: { roles: BUYERS } },
          { path: 'edit/:id', component: PurchaseOrderForm, canActivate: [roleGuard], data: { roles: BUYERS } },
          { path: 'details/:id', component: PurchaseOrderDetails }
        ]
      },
      {
        path: 'goods-receipts',
        canActivate: [roleGuard],
        data: { roles: STOCK },
        children: [
          { path: '', component: GoodsReceipts },
          { path: 'create', component: GoodsReceiptForm, canActivate: [roleGuard], data: { roles: RECEIVERS } },
          { path: 'details/:id', component: GoodsReceiptDetails }
        ]
      },
      {
        path: 'stock',
        canActivate: [roleGuard],
        data: { roles: STOCK },
        children: [
          { path: 'balances', component: StockBalances },
          { path: 'transactions', component: StockTransactions }
        ]
      },
      {
        path: 'stock-adjustments',
        canActivate: [roleGuard],
        data: { roles: RECEIVERS },
        children: [
          { path: '', component: StockAdjustments },
          { path: 'create', component: StockAdjustmentForm },
          { path: 'details/:id', component: StockAdjustmentDetails }
        ]
      },
      {
        path: 'branches',
        children: [
          { path: '', component: Branches, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'create', component: BranchForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'edit/:id', component: BranchForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } }
        ]
      },
      {
        path: 'warehouses',
        children: [
          { path: '', component: Warehouses, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'create', component: WarehouseForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'edit/:id', component: WarehouseForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } }
        ]
      },
      {
        path: 'departments',
        children: [
          { path: '', component: Departments, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'create', component: DepartmentForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } },
          { path: 'edit/:id', component: DepartmentForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin] } }
        ]
      },
      {
        path: 'product-categories',
        children: [
          { path: '', component: ProductCategories, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'create', component: ProductCategoryForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'edit/:id', component: ProductCategoryForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } }
        ]
      },
      {
        path: 'units-of-measure',
        children: [
          { path: '', component: UnitsOfMeasure, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'create', component: UnitOfMeasureForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'edit/:id', component: UnitOfMeasureForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } }
        ]
      },
      {
        path: 'products',
        children: [
          { path: '', component: Products, canActivate: [roleGuard], data: { roles: STOCK } },
          { path: 'create', component: ProductForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'edit/:id', component: ProductForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } }
        ]
      },
      {
        path: 'suppliers',
        children: [
          { path: '', component: Suppliers, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'create', component: SupplierForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } },
          { path: 'edit/:id', component: SupplierForm, canActivate: [roleGuard], data: { roles: [UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser] } }
        ]
      },
    ]
  },

  { path: '', redirectTo: 'admin/dashboard', pathMatch: 'full' },
  { path: '**', redirectTo: 'admin/dashboard' }
];
