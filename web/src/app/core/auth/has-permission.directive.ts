import { Directive, TemplateRef, ViewContainerRef, effect, inject, input } from '@angular/core';
import { SessionService } from '../session/session.service';

/**
 * `*hasPermission="'Organization.User.Manage'"` shows its content only to members holding the permission (any of a
 * list). It only hides buttons; the API remains the real check.
 */
@Directive({ selector: '[hasPermission]' })
export class HasPermissionDirective {
  readonly hasPermission = input.required<string | readonly string[]>();
  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private readonly session = inject(SessionService);
  private shown = false;

  constructor() {
    effect(() => {
      this.session.access(); // re-evaluate when permissions reload
      const allowed = this.session.has(this.hasPermission());
      if (allowed && !this.shown) {
        this.container.createEmbeddedView(this.template);
        this.shown = true;
      } else if (!allowed && this.shown) {
        this.container.clear();
        this.shown = false;
      }
    });
  }
}
