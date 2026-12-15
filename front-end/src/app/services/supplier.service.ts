import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { SupplierDTO } from "../models/supplier/supplier";

@Injectable({ providedIn: 'root' })
export class SupplierService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Supplier}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<SupplierDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<SupplierDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<SupplierDTO>> {
        return this.http.get<ApiResponse<SupplierDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: SupplierDTO): Observable<ApiResponse<SupplierDTO>> {
        return this.http.post<ApiResponse<SupplierDTO>>(this.apiUrl, entity);
    }

    update(entity: SupplierDTO): Observable<ApiResponse<SupplierDTO>> {
        return this.http.put<ApiResponse<SupplierDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }
}
