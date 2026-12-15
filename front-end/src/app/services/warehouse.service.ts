import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { WarehouseDTO } from "../models/warehouse/warehouse";

@Injectable({ providedIn: 'root' })
export class WarehouseService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Warehouse}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<WarehouseDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<WarehouseDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<WarehouseDTO>> {
        return this.http.get<ApiResponse<WarehouseDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: WarehouseDTO): Observable<ApiResponse<WarehouseDTO>> {
        return this.http.post<ApiResponse<WarehouseDTO>>(this.apiUrl, entity);
    }

    update(entity: WarehouseDTO): Observable<ApiResponse<WarehouseDTO>> {
        return this.http.put<ApiResponse<WarehouseDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }
}
