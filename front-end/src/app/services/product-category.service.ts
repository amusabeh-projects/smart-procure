import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { ProductCategoryDTO } from "../models/product-category/product-category";

@Injectable({ providedIn: 'root' })
export class ProductCategoryService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.ProductCategory}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<ProductCategoryDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<ProductCategoryDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<ProductCategoryDTO>> {
        return this.http.get<ApiResponse<ProductCategoryDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: ProductCategoryDTO): Observable<ApiResponse<ProductCategoryDTO>> {
        return this.http.post<ApiResponse<ProductCategoryDTO>>(this.apiUrl, entity);
    }

    update(entity: ProductCategoryDTO): Observable<ApiResponse<ProductCategoryDTO>> {
        return this.http.put<ApiResponse<ProductCategoryDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }
}
