import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { DepartmentDTO } from "../models/department/department";

@Injectable({ providedIn: 'root' })
export class DepartmentService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Department}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<DepartmentDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<DepartmentDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<DepartmentDTO>> {
        return this.http.get<ApiResponse<DepartmentDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: DepartmentDTO): Observable<ApiResponse<DepartmentDTO>> {
        return this.http.post<ApiResponse<DepartmentDTO>>(this.apiUrl, entity);
    }

    update(entity: DepartmentDTO): Observable<ApiResponse<DepartmentDTO>> {
        return this.http.put<ApiResponse<DepartmentDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }
}
