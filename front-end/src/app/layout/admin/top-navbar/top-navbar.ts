import { Component, OnInit, input, output } from '@angular/core';
import { RouterModule } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { AuthService } from '../../../services/auth.service';
import { OrganizationService } from '../../../services/organization.service';
import { TranslatePipe } from '../../../pipes/translate.pipe';
import { LanguageToggle } from '../../user/language-toggle/language-toggle';

/** Top bar: organization name, language switch and the account menu. */
@Component({
  selector: 'app-top-navbar',
  standalone: true,
  imports: [RouterModule, MatToolbarModule, MatButtonModule, MatIconModule, MatMenuModule, TranslatePipe, LanguageToggle],
  templateUrl: './top-navbar.html',
  styleUrl: './top-navbar.css'
})
export class TopNavbar implements OnInit {
  readonly handset = input(false);
  readonly menu = output<void>();

  organizationName = '';
  email = '';
  name = '';
  role = '';

  constructor(private authService: AuthService, private organizationService: OrganizationService) {}

  ngOnInit(): void {
    this.email = this.authService.getEmail() || '';
    this.name = this.authService.getName() || this.email;
    this.role = 'roles.' + this.authService.getRole();

    this.organizationService.get().subscribe(res => {
      if (res.success) this.organizationName = res.result.name;
    });
  }

  signOut(): void {
    this.authService.logout();
  }
}
