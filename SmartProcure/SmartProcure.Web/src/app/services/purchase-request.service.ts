import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { PurchaseRequestDTO } from "../models/purchase-request/purchase-request";
import { UpdateStatusDTO } from "../models/common/update-status-dto";

@Injectable({ providedIn: 'root' })
export class PurchaseRequestService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.PurchaseRequest}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<PurchaseRequestDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<PurchaseRequestDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<PurchaseRequestDTO>> {
        return this.http.get<ApiResponse<PurchaseRequestDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: FormData): Observable<ApiResponse<PurchaseRequestDTO>> {
        return this.http.post<ApiResponse<PurchaseRequestDTO>>(this.apiUrl, entity);
    }

    update(entity: FormData): Observable<ApiResponse<PurchaseRequestDTO>> {
        return this.http.put<ApiResponse<PurchaseRequestDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }

    updateStatus(dto: UpdateStatusDTO): Observable<ApiResponse<PurchaseRequestDTO>> {
        return this.http.put<ApiResponse<PurchaseRequestDTO>>(`${this.apiUrl}/${APIRoutes.UpdateStatus}`, dto);
    }
}
