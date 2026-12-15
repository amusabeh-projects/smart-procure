import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { map, Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { ApiResponse } from '../shared/models/response';
import { AppRoutes } from '../shared/constants/app-routes';
import { LoginDto } from '../models/auth/login.dto';
import { LoginResponseDto } from '../models/auth/login-response.dto';
import { RegisterDto } from '../models/auth/register.dto';
import { MfaSetupDto, MfaVerifyDto } from '../models/auth/mfa.dto';
import { JwtHelperService } from '@auth0/angular-jwt';
import { APIRoutes } from '../shared/constants/api-routes';
import { AppAuthKeys } from '../shared/constants/app-auth-keys';
import { UserRoles } from '../models/enum/user-roles';

// Role mapping from backend RoleId claims
export type AppRole = 'Owner' | 'Admin' | 'Purchaser' | 'Approver' | 'Storekeeper' | 'Requester' | 'Unknown';

const ROLE_MAP: Record<number, AppRole> = {
  [UserRoles.Owner]: 'Owner',
  [UserRoles.Admin]: 'Admin',
  [UserRoles.Purchaser]: 'Purchaser',
  [UserRoles.Approver]: 'Approver',
  [UserRoles.Storekeeper]: 'Storekeeper',
  [UserRoles.Requester]: 'Requester',
};

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Authentication}`;

  private readonly http      = inject(HttpClient);
  private readonly router    = inject(Router);
  private readonly jwtHelper = new JwtHelperService();

  // ── Auth ────────────────────────────────────────────────────────────────

  /** Signs in, or returns requiresMfa / requiresMfaSetup with an mfaToken for owners. */
  login(dto: LoginDto): Observable<LoginResponseDto> {
    return this.http.post<ApiResponse<LoginResponseDto>>(`${this.apiUrl}`, dto).pipe(
      map((res) => this.handleSignIn(res))
    );
  }

  register(dto: RegisterDto): Observable<LoginResponseDto> {
    return this.http.post<ApiResponse<LoginResponseDto>>(`${this.apiUrl}/${APIRoutes.Register}`, dto).pipe(
      map((res) => this.handleSignIn(res))
    );
  }

  isSlugAvailable(slug: string): Observable<ApiResponse<boolean>> {
    return this.http.get<ApiResponse<boolean>>(`${this.apiUrl}/${APIRoutes.SlugAvailable}`, { params: { slug } });
  }

  setupMfa(mfaToken: string): Observable<ApiResponse<MfaSetupDto>> {
    return this.http.post<ApiResponse<MfaSetupDto>>(`${this.apiUrl}/${APIRoutes.SetupMfa}`, { mfaToken });
  }

  verifyMfa(dto: MfaVerifyDto): Observable<LoginResponseDto> {
    return this.http.post<ApiResponse<LoginResponseDto>>(`${this.apiUrl}/${APIRoutes.VerifyMfa}`, dto).pipe(
      map((res) => this.handleSignIn(res))
    );
  }

  logout(): void {
    localStorage.removeItem(AppAuthKeys.TOKEN_KEY);
    this.router.navigateByUrl(AppRoutes.LoginPath);
  }

  getAccessToken(): string | null {
    return localStorage.getItem(AppAuthKeys.TOKEN_KEY);
  }

  isLoggedIn(): boolean {
    const token = this.getAccessToken();
    if (!token) return false;
    try {
      return !this.jwtHelper.isTokenExpired(token);
    } catch {
      this.logout();
      return false;
    }
  }

  private handleSignIn(res: ApiResponse<LoginResponseDto>): LoginResponseDto {
    if (!res?.success) throw new Error(res?.message || 'Login failed');
    if (res.result.token) this.setAccessToken(res.result.token);
    return res.result;
  }

  private setAccessToken(token: string): void {
    localStorage.setItem(AppAuthKeys.TOKEN_KEY, token);
  }

  // ── JWT claim helpers ───────────────────────────────────────────────────

  /** Decode the stored JWT and return the raw payload, or null if invalid. */
  private decodeToken(): Record<string, any> | null {
    const token = this.getAccessToken();
    if (!token) return null;
    try {
      return this.jwtHelper.decodeToken(token);
    } catch {
      return null;
    }
  }

  getUserId(): number | null {
    const payload = this.decodeToken();
    if (!payload) return null;
    const id = Number(payload['UserId']);
    return isNaN(id) ? null : id;
  }

  getRoleId(): number | null {
    const payload = this.decodeToken();
    if (!payload) return null;
    const roleId = Number(payload['RoleId']);
    return isNaN(roleId) ? null : roleId;
  }

  getRole(): AppRole {
    const roleId = this.getRoleId();
    if (roleId === null) return 'Unknown';
    return ROLE_MAP[roleId] ?? 'Unknown';
  }

  hasRole(...roles: number[]): boolean {
    const roleId = this.getRoleId();
    return roleId !== null && roles.includes(roleId);
  }

  getEmail(): string | null {
    const payload = this.decodeToken();
    if (!payload) return null;
    // .NET uses the long-form URI claim name for email
    return (
      payload['email'] ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ??
      null
    );
  }

  getName(): string | null {
    const payload = this.decodeToken();
    if (!payload) return null;
    return (
      payload['unique_name'] ??
      payload['name'] ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ??
      null
    );
  }
}
