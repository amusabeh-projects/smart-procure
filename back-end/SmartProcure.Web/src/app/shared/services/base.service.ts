import { HttpParams } from '@angular/common/http';

export abstract class BaseService {
  protected buildParams(filter: Record<string, any>): HttpParams {
    return Object.entries(filter).reduce((params, [key, value]) => {
      if (value === null || value === undefined || value === '') return params;
      return params.set(key, String(value));
    }, new HttpParams());
  }
}