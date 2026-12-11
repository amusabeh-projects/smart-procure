import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Branch, Member, MemberStatus, Role, RoleGrant } from '../../core/api/models';
import { SKIP_ERROR_TOAST } from '../../core/api/problem';

export interface InviteRequest {
  email: string;
  displayName: string;
  roles: RoleGrant[];
  defaultBranchId: string | null;
  managerId: string | null;
}

@Injectable({ providedIn: 'root' })
export class MembersApi {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBase;
  /** Forms show these errors inline. */
  private readonly quiet = { context: new HttpContext().set(SKIP_ERROR_TOAST, true) };

  list(status: MemberStatus | null, search: string): Observable<Member[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<Member[]>(`${this.api}/members`, { params });
  }

  roles(): Observable<Role[]> {
    return this.http.get<Role[]>(`${this.api}/roles`);
  }

  branches(): Observable<Branch[]> {
    return this.http.get<Branch[]>(`${this.api}/branches`);
  }

  invite(request: InviteRequest): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.api}/members/invitations`, request, this.quiet);
  }

  resend(id: string): Observable<void> {
    return this.http.post<void>(`${this.api}/members/invitations/${id}/resend`, null);
  }

  replaceRoles(id: string, roles: RoleGrant[]): Observable<void> {
    return this.http.put<void>(`${this.api}/members/${id}/roles`, { roles }, this.quiet);
  }

  disable(id: string): Observable<void> {
    return this.http.post<void>(`${this.api}/members/${id}/disable`, null);
  }

  enable(id: string): Observable<void> {
    return this.http.post<void>(`${this.api}/members/${id}/enable`, null);
  }

  makeOwner(id: string, transfer: boolean): Observable<void> {
    return this.http.post<void>(`${this.api}/members/${id}/make-owner`, { transfer });
  }
}
