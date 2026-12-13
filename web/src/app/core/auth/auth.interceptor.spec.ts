import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';
import { tokenResponse } from './test-token';

/** Lets promise-based refreshes and the retries that follow them run. */
const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

describe('authInterceptor', () => {
  let auth: AuthService;
  let client: HttpClient;
  let http: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    auth.clear();
    http.verify();
  });

  it('adds the bearer token to API calls only', async () => {
    const tokens = tokenResponse({ tid: 't1' });
    auth.accept(tokens);
    const api = firstValueFrom(client.get('/api/v1/branches'));
    const other = firstValueFrom(client.get('https://example.com/x'));
    const apiRequest = http.expectOne('/api/v1/branches');
    const otherRequest = http.expectOne('https://example.com/x');
    expect(apiRequest.request.headers.get('Authorization')).toBe(`Bearer ${tokens.accessToken}`);
    expect(otherRequest.request.headers.has('Authorization')).toBe(false);
    apiRequest.flush([]);
    otherRequest.flush([]);
    await Promise.all([api, other]);
  });

  it('refreshes once on a 401 and retries the request once with the new token', async () => {
    auth.accept(tokenResponse({ pv: 1 }));
    const result = firstValueFrom(client.get<string[]>('/api/v1/members'));

    http.expectOne('/api/v1/members').flush({ code: 'auth.permissions_changed' }, { status: 401, statusText: 'Unauthorized' });
    await settle();
    const fresh = tokenResponse({ pv: 2 });
    http.expectOne('/api/v1/auth/refresh').flush(fresh);
    await settle();

    const retry = http.expectOne('/api/v1/members');
    expect(retry.request.headers.get('Authorization')).toBe(`Bearer ${fresh.accessToken}`);
    retry.flush(['ok']);
    expect(await result).toEqual(['ok']);
  });

  it('shares one refresh between parallel requests that all get 401', async () => {
    auth.accept(tokenResponse());
    const a = firstValueFrom(client.get('/api/v1/members'));
    const b = firstValueFrom(client.get('/api/v1/branches'));
    for (const r of http.match((req) => req.url === '/api/v1/members' || req.url === '/api/v1/branches')) {
      r.flush({}, { status: 401, statusText: 'Unauthorized' });
    }
    await settle();
    const refreshes = http.match('/api/v1/auth/refresh');
    expect(refreshes.length).toBe(1);
    refreshes[0].flush(tokenResponse());
    await settle();
    http.match((req) => req.url === '/api/v1/members' || req.url === '/api/v1/branches').forEach((r) => r.flush([]));
    await Promise.all([a, b]);
  });

  it('does not loop: a second 401 after the retry is returned to the caller', async () => {
    auth.accept(tokenResponse());
    const result = firstValueFrom(client.get('/api/v1/members')).catch((e: { status: number }) => e.status);

    http.expectOne('/api/v1/members').flush({}, { status: 401, statusText: 'Unauthorized' });
    await settle();
    http.expectOne('/api/v1/auth/refresh').flush(tokenResponse());
    await settle();
    http.expectOne('/api/v1/members').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(await result).toBe(401);
    http.expectNone('/api/v1/auth/refresh');
  });

  it('sends the person to sign-in when the session cannot be refreshed', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    auth.accept(tokenResponse());
    const result = firstValueFrom(client.get('/api/v1/members')).catch((e: { status: number }) => e.status);

    http.expectOne('/api/v1/members').flush({}, { status: 401, statusText: 'Unauthorized' });
    await settle();
    http.expectOne('/api/v1/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(await result).toBe(401);
    expect(auth.isSignedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/sign-in'], expect.anything());
  });

  it('never refreshes for a wrong password', async () => {
    auth.accept(tokenResponse());
    const result = firstValueFrom(client.post('/api/v1/auth/sign-in', {})).catch((e: { status: number }) => e.status);
    http.expectOne('/api/v1/auth/sign-in').flush({ code: 'auth.invalid_credentials' }, { status: 401, statusText: 'Unauthorized' });
    expect(await result).toBe(401);
    http.expectNone('/api/v1/auth/refresh');
  });
});
