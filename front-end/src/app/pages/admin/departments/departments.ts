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

import { DepartmentService } from '../../../services/department.service';
import { ToastService } from '../../../shared/services/toast.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { PagedQuery } from '../../../shared/models/paged-query';
import { DepartmentDTO } from '../../../models/department/department';
import { LookupService } from '../../../services/lookup.service';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { AuthService } from '../../../services/auth.service';
import { UserRoles } from '../../../models/enum/user-roles';
import { ConfirmDialog, ConfirmData } from '../../../shared/components/confirm-dialog/confirm-dialog';

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatSelectModule, MatMenuModule, TranslatePipe],
  templateUrl: './departments.html',
  styleUrl: './departments.css'
})
export class Departments implements OnInit {

  readonly columns = ['code', 'name', 'branch', 'active', 'actions'];

  searchText = '';
  isActive: boolean | null = null;
  branchId: number | null = null;
  branches: LookupDTO[] = [];

  items: DepartmentDTO[] = [];
  canManage = false;

  currentPage = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(
    private departmentService: DepartmentService,
    private toast: ToastService,
    private lookupService: LookupService,
    private authService: AuthService,
    private dialog: MatDialog
  ) { }

  ngOnInit(): void {

    this.canManage = this.authService.hasRole(UserRoles.Owner, UserRoles.Admin);
    this.lookupService.getLookupValues(LookupType.Branches).subscribe(res => { if (res.success) this.branches = res.result; });
    this.loadItems();
  }

  loadItems() {
    const query: PagedQuery = {
      pageNumber: this.currentPage,
      pageSize: this.pageSize,
      searchText: this.searchText,
      isActive: this.isActive,
      branchId: this.branchId,
    };

    this.departmentService.getAll(query).subscribe({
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

  delete(item: DepartmentDTO) {
    const data: ConfirmData = { title: 'common.deleteTitle', message: 'common.deleteText', confirm: 'common.delete', params: { name: item.name } };
    this.dialog.open(ConfirmDialog, { data }).afterClosed().subscribe(result => {
      if (!result) return;

      this.departmentService.delete(item.id).subscribe({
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
