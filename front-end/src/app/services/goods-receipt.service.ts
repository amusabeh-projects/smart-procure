import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { GoodsReceiptDTO } from "../models/goods-receipt/goods-receipt";

@Injectable({ providedIn: 'root' })
export class GoodsReceiptService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.GoodsReceipt}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<GoodsReceiptDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<GoodsReceiptDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<GoodsReceiptDTO>> {
        return this.http.get<ApiResponse<GoodsReceiptDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: GoodsReceiptDTO): Observable<ApiResponse<GoodsReceiptDTO>> {
        return this.http.post<ApiResponse<GoodsReceiptDTO>>(this.apiUrl, entity);
    }
}
