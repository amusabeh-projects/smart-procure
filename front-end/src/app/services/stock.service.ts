import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { StockBalanceDTO, StockTransactionDTO } from "../models/stock/stock";

@Injectable({ providedIn: 'root' })
export class StockService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Stock}`;

    constructor(private http: HttpClient) {
        super();
    }

    getBalances(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<StockBalanceDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<StockBalanceDTO[]>>>(`${this.apiUrl}/${APIRoutes.StockBalances}`, { params });
    }

    getTransactions(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<StockTransactionDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<StockTransactionDTO[]>>>(`${this.apiUrl}/${APIRoutes.StockTransactions}`, { params });
    }
}
