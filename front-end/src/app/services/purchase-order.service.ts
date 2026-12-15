import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { PurchaseOrderDTO } from "../models/purchase-order/purchase-order";
import { UpdateStatusDTO } from "../models/common/update-status-dto";

@Injectable({ providedIn: 'root' })
export class PurchaseOrderService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.PurchaseOrder}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<PurchaseOrderDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<PurchaseOrderDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<PurchaseOrderDTO>> {
        return this.http.get<ApiResponse<PurchaseOrderDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: PurchaseOrderDTO): Observable<ApiResponse<PurchaseOrderDTO>> {
        return this.http.post<ApiResponse<PurchaseOrderDTO>>(this.apiUrl, entity);
    }

    update(entity: PurchaseOrderDTO): Observable<ApiResponse<PurchaseOrderDTO>> {
        return this.http.put<ApiResponse<PurchaseOrderDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }

    updateStatus(dto: UpdateStatusDTO): Observable<ApiResponse<PurchaseOrderDTO>> {
        return this.http.put<ApiResponse<PurchaseOrderDTO>>(`${this.apiUrl}/${APIRoutes.UpdateStatus}`, dto);
    }

    fromRequest(purchaseRequestId: number): Observable<ApiResponse<PurchaseOrderDTO>> {
        return this.http.get<ApiResponse<PurchaseOrderDTO>>(`${this.apiUrl}/${APIRoutes.PurchaseOrderFromRequest}/${purchaseRequestId}`);
    }
}
