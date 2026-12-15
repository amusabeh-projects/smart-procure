import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDialog } from '@angular/material/dialog';

import { PurchaseRequestService } from '../../../../services/purchase-request.service';
import { AuthService } from '../../../../services/auth.service';
import { FileService } from '../../../../services/file.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { ConfirmData, ConfirmDialog, ConfirmResult } from '../../../../shared/components/confirm-dialog/confirm-dialog';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { PurchaseRequestDTO } from '../../../../models/purchase-request/purchase-request';
import { RequestStatus } from '../../../../models/enum/status-enums';
import { UserRoles } from '../../../../models/enum/user-roles';

@Component({
  selector: 'app-purchase-request-details',
  standalone: true,
  imports: [CommonModule, RouterModule, MatCardModule, MatButtonModule, MatIconModule, MatTableModule, TranslatePipe],
  templateUrl: './purchase-request-details.html',
  styleUrl: './purchase-request-details.css'
})
export class PurchaseRequestDetails implements OnInit {

  readonly lineColumns = ['product', 'quantity', 'price', 'total', 'notes'];

  request: PurchaseRequestDTO | null = null;

  canEdit = false;
  canSubmit = false;
  canDecide = false;
  canCancel = false;
  canOrder = false;
  canDelete = false;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private purchaseRequestService: PurchaseRequestService,
    private authService: AuthService,
    private fileService: FileService,
    private dialog: MatDialog,
    private toast: ToastService
  ) { }

  ngOnInit(): void {
    this.load(Number(this.route.snapshot.paramMap.get('id')));
  }

  load(id: number) {
    this.purchaseRequestService.getById(id).subscribe({
      next: (res) => {
        if (res.success) {
          this.request = res.result;
          this.setPermissions();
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

  /** Mirrors the API's rules so only allowed buttons show; the API still decides. */
  private setPermissions() {
    const r = this.request!;
    const isMine = r.requesterId === this.authService.getUserId();
    const isAdmin = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin);
    const isOwner = this.authService.hasRole(UserRoles.Owner);
    const isApprover = this.authService.hasRole(UserRoles.Admin, UserRoles.Approver);
    const editable = r.statusId === RequestStatus.Draft || r.statusId === RequestStatus.Rejected;

    this.canEdit = editable && (isMine || isAdmin);
    this.canSubmit = editable && (isMine || isAdmin);
    this.canDelete = r.statusId === RequestStatus.Draft && (isMine || isAdmin);
    this.canDecide = r.statusId === RequestStatus.Submitted && (isOwner || (isApprover && !isMine));
    this.canCancel = [RequestStatus.Draft, RequestStatus.Submitted, RequestStatus.Approved].includes(r.statusId) && (isMine || isAdmin);
    this.canOrder = r.statusId === RequestStatus.Approved && this.authService.hasRole(UserRoles.Owner, UserRoles.Admin, UserRoles.Purchaser);
  }

  submit() {
    this.changeStatus(RequestStatus.Submitted);
  }

  approve() {
    this.ask({ title: 'requests.approveTitle', message: 'requests.approveText', confirm: 'requests.approve', withReason: true },
      reason => this.changeStatus(RequestStatus.Approved, reason));
  }

  reject() {
    this.ask({ title: 'requests.rejectTitle', message: 'requests.rejectText', confirm: 'requests.reject', withReason: true, reasonRequired: true },
      reason => this.changeStatus(RequestStatus.Rejected, reason));
  }

  cancelRequest() {
    this.ask({ title: 'requests.cancelTitle', message: 'requests.cancelText', confirm: 'requests.cancel', withReason: true },
      reason => this.changeStatus(RequestStatus.Cancelled, reason));
  }

  delete() {
    this.ask({ title: 'common.deleteTitle', message: 'common.deleteText', confirm: 'common.delete', params: { name: this.request!.number } }, () => {
      this.purchaseRequestService.delete(this.request!.id).subscribe({
        next: (res) => {
          if (res.success) {
            this.toast.success(res.message || '');
            this.router.navigate(['/admin/purchase-requests']);
          } else {
            this.toast.error(res.message || '');
          }
        },
        error: (err) => this.toast.error(this.toast.getErrorMessage(err))
      });
    });
  }

  download(file: any) {
    this.fileService.download(file.path, file.name);
  }

  private ask(data: ConfirmData, then: (reason: string) => void) {
    this.dialog.open(ConfirmDialog, { data }).afterClosed().subscribe((result?: ConfirmResult) => {
      if (result) then(result.reason);
    });
  }

  private changeStatus(statusId: number, reason?: string) {
    this.purchaseRequestService.updateStatus({ id: this.request!.id, statusId, reason: reason || null }).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.success(res.message || '');
          this.request = res.result;
          this.setPermissions();
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }
}
