import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';

import { PurchaseRequestService } from '../../../../services/purchase-request.service';
import { LookupService } from '../../../../services/lookup.service';
import { FileService } from '../../../../services/file.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';

@Component({
  selector: 'app-purchase-request-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatTableModule, MatDatepickerModule, TranslatePipe],
  providers: [provideNativeDateAdapter()],
  templateUrl: './purchase-request-form.html',
  styleUrl: './purchase-request-form.css'
})
export class PurchaseRequestForm implements OnInit {

  readonly lineColumns = ['product', 'quantity', 'price', 'notes', 'remove'];

  // ================= LOOKUPS =================
  branches: LookupDTO[] = [];
  departments: LookupDTO[] = [];
  priorities: LookupDTO[] = [];
  products: LookupDTO[] = [];

  // ================= STATE =================
  isEdit = false;
  id: number | null = null;
  busy = false;
  error = '';

  // ================= FILES =================
  attachments: File[] = [];
  deletedAttachmentIds: number[] = [];

  // ================= MODEL =================
  model: any = {
    branchId: null,
    departmentId: null,
    priorityId: 2,
    requiredDate: null,
    justification: '',
    lines: [] as any[],
    savedAttachments: [] as any[]
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private purchaseRequestService: PurchaseRequestService,
    private lookupService: LookupService,
    private fileService: FileService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');

    this.isEdit = !!id;

    if (this.isEdit) {
      this.id = Number(id);
      this.loadById();
    } else {
      this.addLine();
    }

    this.loadLookups();
  }

  loadLookups() {
    this.lookupService.getLookupValues(LookupType.Branches)
      .subscribe(res => {
        if (res.success) {
          this.branches = res.result;
          if (!this.isEdit && !this.model.branchId && this.branches.length === 1) this.model.branchId = this.branches[0].id;
        }
      });

    this.lookupService.getLookupValues(LookupType.Departments)
      .subscribe(res => { if (res.success) this.departments = res.result; });

    this.lookupService.getLookupValues(LookupType.RequestPriorities)
      .subscribe(res => { if (res.success) this.priorities = res.result; });

    this.lookupService.getLookupValues(LookupType.Products)
      .subscribe(res => { if (res.success) this.products = res.result; });
  }

  loadById() {
    this.purchaseRequestService.getById(this.id!).subscribe({
      next: (res) => {
        if (!res.success) {
          this.toast.error(res.message || '');
          return;
        }

        const r = res.result;
        this.model = {
          branchId: r.branchId,
          departmentId: r.departmentId,
          priorityId: r.priorityId,
          requiredDate: r.requiredDate ? new Date(r.requiredDate) : null,
          justification: r.justification || '',
          lines: r.lines.map(l => ({ ...l })),
          savedAttachments: r.savedAttachments || []
        };
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  // ================= LINES =================
  addLine() {
    this.model.lines = [...this.model.lines, { id: 0, productId: null, quantity: 1, estimatedUnitPrice: 0, notes: '' }];
  }

  removeLine(index: number) {
    this.model.lines = this.model.lines.filter((_: any, i: number) => i !== index);
  }

  get estimatedTotal(): number {
    return this.model.lines.reduce((sum: number, l: any) => sum + (Number(l.quantity) || 0) * (Number(l.estimatedUnitPrice) || 0), 0);
  }

  // ================= FILES =================
  onAttachmentsChange(event: Event) {
    const input = event.target as HTMLInputElement;
    this.attachments = Array.from(input.files ?? []);
  }

  download(file: any) {
    this.fileService.download(file.path, file.name);
  }

  removeSavedAttachment(file: any) {
    this.model.savedAttachments = this.model.savedAttachments.filter((x: any) => x.id !== file.id);
    this.deletedAttachmentIds.push(file.id);
  }

  // ================= SAVE =================
  save() {
    this.error = '';
    const lines = this.model.lines.filter((l: any) => l.productId);

    if (!this.model.branchId || lines.length === 0 || lines.some((l: any) => !(Number(l.quantity) > 0))) {
      this.error = this.language.translate('requests.linesRequired');
      return;
    }

    const formData = this.buildFormData(lines);

    const request = this.isEdit
      ? this.purchaseRequestService.update(formData)
      : this.purchaseRequestService.create(formData);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/purchase-requests/details', res.result.id]);
        } else {
          this.error = res.message || '';
        }
      },
      error: (err) => {
        this.busy = false;
        this.error = this.toast.getErrorMessage(err);
      }
    });
  }

  buildFormData(lines: any[]): FormData {
    const fd = new FormData();

    fd.append('id', this.id?.toString() || '0');
    fd.append('branchId', String(this.model.branchId));
    if (this.model.departmentId) fd.append('departmentId', String(this.model.departmentId));
    fd.append('priorityId', String(this.model.priorityId || 2));
    if (this.model.requiredDate) fd.append('requiredDate', this.toIsoDate(this.model.requiredDate));
    fd.append('justification', this.model.justification || '');

    // Lines travel as JSON text next to the files.
    fd.append('linesJson', JSON.stringify(lines.map((l: any) => ({
      productId: l.productId,
      quantity: Number(l.quantity),
      estimatedUnitPrice: Number(l.estimatedUnitPrice) || 0,
      notes: l.notes || null
    }))));

    this.attachments.forEach(file => fd.append('files', file));
    this.deletedAttachmentIds.forEach(id => fd.append('deletedAttachmentIds', id.toString()));

    return fd;
  }

  private toIsoDate(date: Date): string {
    const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
    return local.toISOString().substring(0, 10);
  }
}
