import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDialog } from '@angular/material/dialog';

import { PurchaseOrderService } from '../../../../services/purchase-order.service';
import { AuthService } from '../../../../services/auth.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { ConfirmData, ConfirmDialog, ConfirmResult } from '../../../../shared/components/confirm-dialog/confirm-dialog';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { PurchaseOrderDTO } from '../../../../models/purchase-order/purchase-order';
import { PurchaseOrderStatus } from '../../../../models/enum/status-enums';
import { UserRoles } from '../../../../models/enum/user-roles';

@Component({
  selector: 'app-purchase-order-details',
  standalone: true,
  imports: [CommonModule, RouterModule, MatCardModule, MatButtonModule, MatIconModule, MatTableModule, TranslatePipe],
  templateUrl: './purchase-order-details.html',
  styleUrl: './purchase-order-details.css'
})
export class PurchaseOrderDetails implements OnInit {

  readonly lineColumns = ['product', 'quantity', 'price', 'total', 'received'];

  order: PurchaseOrderDTO | null = null;

  canEdit = false;
  canIssue = false;
  canCancel = false;
  canReceive = false;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private purchaseOrderService: PurchaseOrderService,
    private authService: AuthService,
    private dialog: MatDialog,
    private toast: ToastService
  ) { }

  ngOnInit(): void {
    this.purchaseOrderService.getById(Number(this.route.snapshot.paramMap.get('id'))).subscribe({
      next: (res) => {
        if (res.success) this.setOrder(res.result);
        else this.toast.error(res.message || '');
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  statusClass(statusId: number): string {
    return ({ 1: 'pending', 2: 'attention', 3: 'attention', 4: 'good', 5: '' } as Record<number, string>)[statusId] ?? '';
  }

  private setOrder(order: PurchaseOrderDTO) {
    this.order = order;
    const buyer = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser);
    const receiver = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Storekeeper);
    const nothingReceived = order.lines.every(l => l.receivedQuantity === 0);

    this.canEdit = buyer && order.statusId === PurchaseOrderStatus.Draft;
    this.canIssue = this.canEdit;
    this.canCancel = buyer && nothingReceived
      && (order.statusId === PurchaseOrderStatus.Draft || order.statusId === PurchaseOrderStatus.Issued);
    this.canReceive = receiver
      && (order.statusId === PurchaseOrderStatus.Issued || order.statusId === PurchaseOrderStatus.PartiallyReceived);
  }

  issue() {
    this.ask({ title: 'orders.issueTitle', message: 'orders.issueText', confirm: 'orders.issue', params: { name: this.order!.supplierName } },
      () => this.changeStatus(PurchaseOrderStatus.Issued));
  }

  cancelOrder() {
    this.ask({ title: 'orders.cancelTitle', message: 'orders.cancelText', confirm: 'orders.cancel', withReason: true },
      reason => this.changeStatus(PurchaseOrderStatus.Cancelled, reason));
  }

  delete() {
    this.ask({ title: 'common.deleteTitle', message: 'common.deleteText', confirm: 'common.delete', params: { name: this.order!.number } }, () => {
      this.purchaseOrderService.delete(this.order!.id).subscribe({
        next: (res) => {
          if (res.success) {
            this.toast.success(res.message || '');
            this.router.navigate(['/admin/purchase-orders']);
          } else {
            this.toast.error(res.message || '');
          }
        },
        error: (err) => this.toast.error(this.toast.getErrorMessage(err))
      });
    });
  }

  print() {
    window.print();
  }

  private ask(data: ConfirmData, then: (reason: string) => void) {
    this.dialog.open(ConfirmDialog, { data }).afterClosed().subscribe((result?: ConfirmResult) => {
      if (result) then(result.reason);
    });
  }

  private changeStatus(statusId: number, reason?: string) {
    this.purchaseOrderService.updateStatus({ id: this.order!.id, statusId, reason: reason || null }).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.success(res.message || '');
          this.setOrder(res.result);
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }
}
