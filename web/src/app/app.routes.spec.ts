import { routes } from './app.routes';
import { PublicLayout } from './features/shell/public-layout';
import { ShellLayout } from './features/shell/shell-layout';

/**
 * Both layouts sit on ''. For "/" the router takes the first of them, even when none of its children matches, so the
 * signed-in layout (which has the dashboard on '') must come first; otherwise "/" shows an empty public page.
 */
describe('routes', () => {
  it('lists the signed-in layout before the public one', () => {
    expect(routes.filter((r) => r.path === '').map((r) => r.component)).toEqual([ShellLayout, PublicLayout]);
  });

  it('gives "/" to the dashboard and never to a public page', () => {
    const shell = routes.find((r) => r.component === ShellLayout)!;
    const publicPages = routes.find((r) => r.component === PublicLayout)!;
    expect(shell.children!.some((c) => c.path === '')).toBe(true);
    expect(publicPages.children!.some((c) => c.path === '')).toBe(false);
  });
});
