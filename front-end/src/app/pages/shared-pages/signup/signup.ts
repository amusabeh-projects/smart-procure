import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { AuthService } from '../../../services/auth.service';
import { LookupService } from '../../../services/lookup.service';
import { LanguageService } from '../../../shared/services/language.service';
import { LookupDTO } from '../../../models/lookup/lookup-dto';
import { LookupType } from '../../../models/enum/lookup-type-enum';
import { AppRoutes } from '../../../shared/constants/app-routes';
import { TranslatePipe } from '../../../pipes/translate.pipe';

/** One form: the person, the organization and its web address. The owner then turns on two-step sign-in. */
@Component({
  selector: 'app-signup',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, TranslatePipe],
  templateUrl: './signup.html',
  styleUrl: './signup.css'
})
export class Signup implements OnInit {

  countries: LookupDTO[] = [];
  industries: LookupDTO[] = [];

  error = '';
  busy = false;
  slugState: 'unknown' | 'ok' | 'taken' = 'unknown';
  private slugEdited = false;

  model: any = {
    fullName: '',
    email: '',
    password: '',
    organizationName: '',
    slug: '',
    countryId: 1,
    industryId: null,
    preferredLanguage: 'en'
  };

  constructor(
    private authService: AuthService,
    private lookupService: LookupService,
    private language: LanguageService,
    private router: Router
  ) { }

  ngOnInit(): void {
    this.model.preferredLanguage = this.language.current;

    this.lookupService.getLookupValues(LookupType.Countries)
      .subscribe(res => {
        if (res.success) this.countries = res.result;
      });

    this.lookupService.getLookupValues(LookupType.Industries)
      .subscribe(res => {
        if (res.success) this.industries = res.result;
      });
  }

  onOrganizationNameChange() {
    if (this.slugEdited) return;
    this.model.slug = (this.model.organizationName || '')
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '')
      .substring(0, 63);
    this.slugState = 'unknown';
  }

  onSlugInput() {
    this.slugEdited = true;
    this.slugState = 'unknown';
  }

  checkSlug() {
    if (!this.model.slug) return;
    this.authService.isSlugAvailable(this.model.slug).subscribe(res => {
      this.slugState = res.success ? (res.result ? 'ok' : 'taken') : 'unknown';
    });
  }

  submit() {
    this.error = '';

    if (!this.model.fullName || !this.model.email || !this.model.organizationName || !this.model.slug
      || !this.model.countryId || !this.model.industryId) {
      this.error = this.language.translate('common.requiredFields');
      return;
    }

    if (this.model.password.length < 10) {
      this.error = this.language.translate('fields.passwordHint');
      return;
    }

    this.busy = true;
    this.authService.register(this.model).subscribe({
      next: (response) => {
        this.busy = false;
        // Owners must turn on two-step sign-in before their first session.
        this.router.navigate([AppRoutes.LoginPath], { state: { mfaToken: response.mfaToken } });
      },
      error: (err) => {
        this.busy = false;
        this.error = err?.error?.message || err?.message || this.language.translate('errors.generic');
      }
    });
  }
}
