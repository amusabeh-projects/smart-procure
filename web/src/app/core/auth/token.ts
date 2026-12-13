/** The claims SmartProcure puts in its access token. */
export interface TokenClaims {
  sub: string;
  tid?: string;
  mid?: string;
  pv?: number;
  sid?: string;
  amr: string[];
  exp: number;
}

/** Reads the payload. The signature is the API's business; the app only needs the ids and the expiry. */
export function decodeToken(token: string | null): TokenClaims | null {
  if (!token) return null;
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = decodeURIComponent(
      atob(payload.padEnd(payload.length + ((4 - (payload.length % 4)) % 4), '='))
        .split('')
        .map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'))
        .join(''),
    );
    const raw = JSON.parse(json) as Record<string, unknown>;
    const amr = raw['amr'];
    return {
      sub: String(raw['sub']),
      tid: raw['tid'] ? String(raw['tid']) : undefined,
      mid: raw['mid'] ? String(raw['mid']) : undefined,
      pv: raw['pv'] !== undefined ? Number(raw['pv']) : undefined,
      sid: raw['sid'] ? String(raw['sid']) : undefined,
      amr: Array.isArray(amr) ? amr.map(String) : amr ? [String(amr)] : [],
      exp: Number(raw['exp']),
    };
  } catch {
    return null;
  }
}
