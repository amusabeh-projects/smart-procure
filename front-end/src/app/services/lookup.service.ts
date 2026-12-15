import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';
import { ApiResponse } from '../shared/models/response';
import { APIRoutes } from '../shared/constants/api-routes';
import { LookupDTO } from '../models/lookup/lookup-dto';

@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Lookup}`;

  constructor(private http: HttpClient) {}

  getLookupValues(type: number): Observable<ApiResponse<LookupDTO[]>> {
    return this.http.get<ApiResponse<LookupDTO[]>>(`${this.apiUrl}/${type}`);
  }
}