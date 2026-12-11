import { Injectable, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Problem, problemOf } from '../api/problem';

/** Turns an API problem into a sentence in the current language: the code's translation, else a generic one. */
@Injectable({ providedIn: 'root' })
export class ErrorMessages {
  private readonly translate = inject(TranslateService);

  of(error: unknown): string {
    return this.forProblem(problemOf(error));
  }

  forProblem(problem: Problem): string {
    if (problem.code) {
      const key = `errors.${problem.code}`;
      const text = this.translate.instant(key);
      if (text !== key) return text;
    }
    if (problem.status === 0) return this.translate.instant('errors.network');
    if (problem.status === 400 && problem.errors) return this.translate.instant('errors.validation');
    if (problem.status === 423) return this.translate.instant('errors.tenant.read_only');
    if (problem.status >= 500) return this.translate.instant('errors.server');
    // An unmapped code: the API's English title is better than nothing.
    return problem.title ?? this.translate.instant('errors.generic');
  }
}
