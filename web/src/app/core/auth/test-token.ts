/** An unsigned JWT with the given claims, for unit tests (the app never checks signatures). */
export function testToken(claims: Record<string, unknown>, expiresInSeconds = 900): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
  const exp = Math.floor(Date.now() / 1000) + expiresInSeconds;
  return `${encode({ alg: 'none', typ: 'JWT' })}.${encode({ sub: 'user-1', sid: 'session-1', amr: ['pwd'], exp, ...claims })}.sig`;
}

export function tokenResponse(claims: Record<string, unknown> = {}, expiresInSeconds = 900) {
  return {
    accessToken: testToken(claims, expiresInSeconds),
    expiresAt: new Date(Date.now() + expiresInSeconds * 1000).toISOString(),
    tenantId: (claims['tid'] as string | undefined) ?? null,
  };
}
