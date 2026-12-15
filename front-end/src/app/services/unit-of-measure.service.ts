import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { UnitOfMeasureDTO } from "../models/unit-of-measure/unit-of-measure";

@Injectable({ providedIn: 'root' })
export class UnitOfMeasureService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.UnitOfMeasure}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<UnitOfMeasureDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<UnitOfMeasureDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<UnitOfMeasureDTO>> {
        return this.http.get<ApiResponse<UnitOfMeasureDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: UnitOfMeasureDTO): Observable<ApiResponse<UnitOfMeasureDTO>> {
        return this.http.post<ApiResponse<UnitOfMeasureDTO>>(this.apiUrl, entity);
    }

    update(entity: UnitOfMeasureDTO): Observable<ApiResponse<UnitOfMeasureDTO>> {
        return this.http.put<ApiResponse<UnitOfMeasureDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }
}
