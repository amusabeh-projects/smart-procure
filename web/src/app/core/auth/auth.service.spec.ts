import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';
import { tokenResponse } from './test-token';

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    auth.clear();
    http.verify();
  });

  it('queues parallel refreshes behind a single call', async () => {
    const first = auth.refresh();
    const second = auth.refresh();
    const third = auth.refresh();

    const requests = http.match('/api/v1/auth/refresh');
    expect(requests.length).toBe(1);
    expect(requests[0].request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    expect(requests[0].request.headers.has('Authorization')).toBe(false);
    requests[0].flush(tokenResponse({ tid: 'tenant-1' }));

    expect(await Promise.all([first, second, third])).toEqual([true, true, true]);
    expect(auth.tenantId()).toBe('tenant-1');

    // Once finished, the next refresh is a new call.
    const next = auth.refresh();
    http.expectOne('/api/v1/auth/refresh').flush(tokenResponse());
    expect(await next).toBe(true);
  });

  it('forgets the session when the refresh cookie is no longer valid', async () => {
    auth.accept(tokenResponse());
    const result = auth.refresh();
    http.expectOne('/api/v1/auth/refresh').flush({ code: 'auth.session_expired' }, { status: 401, statusText: 'Unauthorized' });
    expect(await result).toBe(false);
    expect(auth.isSignedIn()).toBe(false);
  });

  it('waits once for another tab that is rotating the same session', async () => {
    vi.useFakeTimers();
    try {
      const result = auth.refresh();
      http.expectOne('/api/v1/auth/refresh').flush({ code: 'auth.refresh_in_progress' }, { status: 409, statusText: 'Conflict' });
      await vi.advanceTimersByTimeAsync(500);
      http.expectOne('/api/v1/auth/refresh').flush(tokenResponse());
      expect(await result).toBe(true);
    } finally {
      vi.useRealTimers();
    }
  });

  it('refreshes 60 seconds before the access token expires', async () => {
    vi.useFakeTimers();
    try {
      auth.accept(tokenResponse({}, 600)); // expires in 10 minutes
      await vi.advanceTimersByTimeAsync(538_000);
      http.expectNone('/api/v1/auth/refresh');
      await vi.advanceTimersByTimeAsync(3_000); // 9 minutes in: 60 s before expiry
      http.expectOne('/api/v1/auth/refresh').flush(tokenResponse());
    } finally {
      vi.useRealTimers();
    }
  });

  it('reports a second step instead of a session when the account uses MFA', async () => {
    const result = auth.signIn('a@example.com', 'secret password');
    http.expectOne('/api/v1/auth/sign-in').flush({ status: 'mfa_required', challenge: 'c1' }, { status: 202, statusText: 'Accepted' });
    expect(await result).toEqual({ status: 'mfa_required', challenge: 'c1' });
    expect(auth.isSignedIn()).toBe(false);
  });
});
