import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { OrganizationService } from '../../../services/organization.service';
import { LookupService } from '../../../services/lookup.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LanguageService } from '../../../shared/services/language.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { OrganizationDTO } from '../../../models/organization/organization';

@Component({
  selector: 'app-organization',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, TranslatePipe],
  templateUrl: './organization.html',
  styleUrl: './organization.css'
})
export class Organization implements OnInit {

  countries: LookupDTO[] = [];
  currencies: LookupDTO[] = [];
  industries: LookupDTO[] = [];

  model: any = null;
  organization: OrganizationDTO | null = null;
  error = '';
  busy = false;

  constructor(
    private organizationService: OrganizationService,
    private lookupService: LookupService,
    private toast: ToastService,
    private language: LanguageService,
    private router: Router
  ) { }

  ngOnInit(): void {
    this.lookupService.getLookupValues(LookupType.Countries).subscribe(res => { if (res.success) this.countries = res.result; });
    this.lookupService.getLookupValues(LookupType.Currencies).subscribe(res => { if (res.success) this.currencies = res.result; });
    this.lookupService.getLookupValues(LookupType.Industries).subscribe(res => { if (res.success) this.industries = res.result; });
    this.load();
  }

  load() {
    this.organizationService.get().subscribe({
      next: (res) => {
        if (res.success) {
          this.organization = res.result;
          this.model = { ...res.result };
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  save() {
    this.error = '';
    if (!this.model.name || !this.model.countryId || !this.model.currencyId || !this.model.industryId) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    this.busy = true;
    this.organizationService.update(this.model).subscribe({
      next: (res) => {
        this.busy = false;
        if (res.success) {
          this.toast.success(res.message || '');
          this.organization = res.result;
          this.model = { ...res.result };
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

  completeSetup() {
    this.organizationService.completeSetup().subscribe({
      next: (res) => {
        if (res.success) {
          this.router.navigate(['/admin/dashboard']);
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }
}
