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
import { MatMenuModule } from '@angular/material/menu';
import { MatDialog } from '@angular/material/dialog';

import { UserService } from '../../../services/user.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { UserDTO } from '../../../models/user/user';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { ConfirmDialog, ConfirmData } from '../../../shared/components/confirm-dialog/confirm-dialog';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, MatMenuModule, TranslatePipe],
  templateUrl: './users.html',
  styleUrl: './users.css'
})
export class Users implements OnInit {

  readonly columns = ['name', 'role', 'branch', 'lastLogin', 'status', 'actions'];

  searchText = '';
  roleId: number | null = null;
  roles: LookupDTO[] = [];
  statusId: number | null = null;

  items: UserDTO[] = [];
  canManage = true;

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private userService: UserService,
    private toast: ToastService,
    private lookupService: LookupService,
    private dialog: MatDialog
  ) { }

  ngOnInit(): void {


    this.lookupService.getLookupValues(LookupType.Roles).subscribe(res => { if (res.success) this.roles = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      roleId: this.roleId,
      statusId: this.statusId,
    };

    this.userService.getAll(query).subscribe({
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

  deactivate(item: UserDTO) {
    const data: ConfirmData = { title: 'members.disableTitle', message: 'members.disableText', confirm: 'members.disable', params: { name: item.fullName } };
    this.dialog.open(ConfirmDialog, { data }).afterClosed().subscribe(result => {
      if (!result) return;

      this.userService.delete(item.id).subscribe({
        next: (res) => {
          if (res.success) {
            this.toast.success(res.message || '');
            this.loadItems();
          } else {
            this.toast.error(res.message || '');
          }
        },
        error: (err) => this.toast.error(this.toast.getErrorMessage(err))
      });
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
