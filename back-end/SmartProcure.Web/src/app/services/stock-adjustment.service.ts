import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { StockAdjustmentDTO } from "../models/stock-adjustment/stock-adjustment";

@Injectable({ providedIn: 'root' })
export class StockAdjustmentService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.StockAdjustment}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<StockAdjustmentDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<StockAdjustmentDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<StockAdjustmentDTO>> {
        return this.http.get<ApiResponse<StockAdjustmentDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: StockAdjustmentDTO): Observable<ApiResponse<StockAdjustmentDTO>> {
        return this.http.post<ApiResponse<StockAdjustmentDTO>>(this.apiUrl, entity);
    }
}
