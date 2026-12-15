import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { toDataURL } from 'qrcode';
import { AuthService } from '../../../services/auth.service';
import { LanguageService } from '../../../shared/services/language.service';
import { AppRoutes } from '../../../shared/constants/app-routes';
import { LoginResponseDto } from '../../../models/auth/login-response.dto';
import { TranslatePipe } from '../../../pipes/translate.pipe';

type LoginStep = 'password' | 'code' | 'setup';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, MatButtonModule, MatFormFieldModule, MatInputModule, TranslatePipe],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login implements OnInit {

  model: any = {
    email: '',
    password: ''
  };

  step: LoginStep = 'password';
  error = '';
  busy = false;

  // Two-step sign-in (owners)
  mfaToken: string | null = null;
  secret = '';
  qr = '';
  code = '';

  constructor(
    private authService: AuthService,
    private language: LanguageService,
    private router: Router
  ) { }

  ngOnInit() {
    // Arriving from sign-up: the new owner turns on two-step sign-in right away.
    const state = history.state as { mfaToken?: string };
    if (state?.mfaToken) {
      this.mfaToken = state.mfaToken;
      this.startSetup();
    }
  }

  signIn() {
    if (!this.model.email || !this.model.password) return;

    this.run(() => this.authService.login({ email: this.model.email.trim(), password: this.model.password }));
  }

  verify() {
    if (!this.mfaToken || !/^\d{6}$/.test(this.code.trim())) return;

    this.run(() => this.authService.verifyMfa({ mfaToken: this.mfaToken!, code: this.code.trim() }));
  }

  backToPassword() {
    this.step = 'password';
    this.mfaToken = null;
    this.code = '';
    this.error = '';
  }

  private run(action: () => ReturnType<AuthService['login']>) {
    this.busy = true;
    this.error = '';

    action().subscribe({
      next: (response) => {
        this.busy = false;
        this.handleResponse(response);
      },
      error: (err) => {
        this.busy = false;
        this.code = '';
        this.error = err?.error?.message || err?.message || this.language.translate('errors.generic');
      }
    });
  }

  private handleResponse(response: LoginResponseDto) {
    if (response.requiresMfaSetup && response.mfaToken) {
      this.mfaToken = response.mfaToken;
      this.startSetup();
      return;
    }

    if (response.requiresMfa && response.mfaToken) {
      this.mfaToken = response.mfaToken;
      this.code = '';
      this.step = 'code';
      return;
    }

    if (response.token) {
      this.language.set(response.preferredLanguage === 'ar' ? 'ar' : 'en', false);
      this.router.navigateByUrl(response.isSetupCompleted ? AppRoutes.DashboardPath : AppRoutes.OrganizationPath);
    }
  }

  private startSetup() {
    this.step = 'setup';
    this.code = '';
    this.authService.setupMfa(this.mfaToken!).subscribe({
      next: async (res) => {
        if (!res.success) {
          this.error = res.message || '';
          return;
        }
        this.secret = res.result.secret.replace(/(.{4})/g, '$1 ').trim();
        this.qr = await toDataURL(res.result.otpAuthUri, { width: 200, margin: 1 });
      },
      error: (err) => {
        this.backToPassword();
        this.error = err?.error?.message || this.language.translate('errors.generic');
      }
    });
  }
}
