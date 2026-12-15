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

import { PurchaseOrderService } from '../../../../services/purchase-order.service';
import { OrganizationService } from '../../../../services/organization.service';
import { LookupService } from '../../../../services/lookup.service';
import { ToastService } from '../../../../shared/services/toast.service';
import { LanguageService } from '../../../../shared/services/language.service';
import { TranslatePipe } from '../../../../pipes/translate.pipe';
import { LookupDTO } from '../../../../models/lookup/lookup-dto';
import { LookupType } from '../../../../models/enum/lookup-type-enum';
import { PurchaseOrderDTO } from '../../../../models/purchase-order/purchase-order';

@Component({
  selector: 'app-purchase-order-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatTableModule, MatDatepickerModule, TranslatePipe],
  providers: [provideNativeDateAdapter()],
  templateUrl: './purchase-order-form.html',
  styleUrl: './purchase-order-form.css'
})
export class PurchaseOrderForm implements OnInit {

  readonly lineColumns = ['product', 'quantity', 'price', 'total', 'remove'];

  // ================= LOOKUPS =================
  suppliers: LookupDTO[] = [];
  warehouses: LookupDTO[] = [];
  currencies: LookupDTO[] = [];
  products: LookupDTO[] = [];

  // ================= STATE =================
  isEdit = false;
  id: number | null = null;
  busy = false;
  error = '';

  // ================= MODEL =================
  model: any = {
    supplierId: null,
    purchaseRequestId: null,
    purchaseRequestNumber: null,
    warehouseId: null,
    currencyId: null,
    orderDate: new Date(),
    expectedDate: null,
    notes: '',
    lines: [] as any[]
  };

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private purchaseOrderService: PurchaseOrderService,
    private organizationService: OrganizationService,
    private lookupService: LookupService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    const purchaseRequestId = this.route.snapshot.queryParamMap.get('purchaseRequestId');

    this.isEdit = !!id;

    if (this.isEdit) {
      this.id = Number(id);
      this.purchaseOrderService.getById(this.id).subscribe({
        next: (res) => res.success ? this.fill(res.result) : this.toast.error(res.message || ''),
        error: (err) => this.toast.error(this.toast.getErrorMessage(err))
      });
    } else if (purchaseRequestId) {
      this.purchaseOrderService.fromRequest(Number(purchaseRequestId)).subscribe({
        next: (res) => res.success ? this.fill(res.result) : this.toast.error(res.message || ''),
        error: (err) => this.toast.error(this.toast.getErrorMessage(err))
      });
    } else {
      this.addLine();
      this.organizationService.get().subscribe(res => { if (res.success) this.model.currencyId = res.result.currencyId; });
    }

    this.loadLookups();
  }

  loadLookups() {
    this.lookupService.getLookupValues(LookupType.Suppliers).subscribe(res => { if (res.success) this.suppliers = res.result; });
    this.lookupService.getLookupValues(LookupType.Warehouses).subscribe(res => {
      if (res.success) {
        this.warehouses = res.result;
        if (!this.model.warehouseId && this.warehouses.length === 1) this.model.warehouseId = this.warehouses[0].id;
      }
    });
    this.lookupService.getLookupValues(LookupType.Currencies).subscribe(res => { if (res.success) this.currencies = res.result; });
    this.lookupService.getLookupValues(LookupType.Products).subscribe(res => { if (res.success) this.products = res.result; });
  }

  private fill(o: PurchaseOrderDTO) {
    this.model = {
      supplierId: o.supplierId,
      purchaseRequestId: o.purchaseRequestId,
      purchaseRequestNumber: o.purchaseRequestNumber,
      warehouseId: o.warehouseId || this.model.warehouseId,
      currencyId: o.currencyId,
      orderDate: o.orderDate ? new Date(o.orderDate) : new Date(),
      expectedDate: o.expectedDate ? new Date(o.expectedDate) : null,
      notes: o.notes || '',
      lines: o.lines.map(l => ({ productId: l.productId, quantity: l.quantity, unitPrice: l.unitPrice }))
    };
  }

  // ================= LINES =================
  addLine() {
    this.model.lines = [...this.model.lines, { productId: null, quantity: 1, unitPrice: 0 }];
  }

  removeLine(index: number) {
    this.model.lines = this.model.lines.filter((_: any, i: number) => i !== index);
  }

  get total(): number {
    return this.model.lines.reduce((sum: number, l: any) => sum + (Number(l.quantity) || 0) * (Number(l.unitPrice) || 0), 0);
  }

  // ================= SAVE =================
  save() {
    this.error = '';
    const lines = this.model.lines.filter((l: any) => l.productId);

    if (!this.model.supplierId || !this.model.warehouseId || !this.model.currencyId || lines.length === 0
      || lines.some((l: any) => !(Number(l.quantity) > 0))) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    const payload: any = {
      id: this.id ?? 0,
      supplierId: this.model.supplierId,
      purchaseRequestId: this.model.purchaseRequestId,
      warehouseId: this.model.warehouseId,
      currencyId: this.model.currencyId,
      orderDate: this.toIsoDate(this.model.orderDate),
      expectedDate: this.model.expectedDate ? this.toIsoDate(this.model.expectedDate) : null,
      notes: this.model.notes || null,
      lines: lines.map((l: any) => ({ productId: l.productId, quantity: Number(l.quantity), unitPrice: Number(l.unitPrice) || 0 }))
    };

    const request = this.isEdit
      ? this.purchaseOrderService.update(payload)
      : this.purchaseOrderService.create(payload);

    this.busy = true;
    request.subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.router.navigate(['/admin/purchase-orders/details', res.result.id]);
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

  private toIsoDate(date: Date): string {
    const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
    return local.toISOString().substring(0, 10);
  }
}
