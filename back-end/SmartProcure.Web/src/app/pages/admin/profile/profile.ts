import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { UserService } from '../../../services/user.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LanguageService } from '../../../shared/services/language.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';

/** My account: profile, password, and whether two-step sign-in is on. */
@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, TranslatePipe],
  templateUrl: './profile.html',
  styleUrl: './profile.css'
})
export class Profile implements OnInit {

  model: any = null;

  password: any = {
    currentPassword: '',
    newPassword: ''
  };
  passwordError = '';

  constructor(
    private userService: UserService,
    private toast: ToastService,
    private language: LanguageService
  ) { }

  ngOnInit(): void {
    this.userService.getProfile().subscribe({
      next: (res) => {
        if (res.success) this.model = { ...res.result };
        else this.toast.error(res.message || '');
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  save() {
    this.userService.updateProfile(this.model).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.success(this.language.translate('account.saved'));
          // A changed language applies right away.
          this.language.set(res.result.preferredLanguage === 'ar' ? 'ar' : 'en');
        } else {
          this.toast.error(res.message || '');
        }
      },
      error: (err) => this.toast.error(this.toast.getErrorMessage(err))
    });
  }

  changePassword() {
    this.passwordError = '';
    this.userService.changePassword(this.password).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.success(res.message || '');
          this.password = { currentPassword: '', newPassword: '' };
        } else {
          this.passwordError = res.message || '';
        }
      },
      error: (err) => this.passwordError = this.toast.getErrorMessage(err)
    });
  }
}
