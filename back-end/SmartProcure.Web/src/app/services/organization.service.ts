import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { OrganizationDTO } from "../models/organization/organization";

@Injectable({ providedIn: 'root' })
export class OrganizationService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Organization}`;

    constructor(private http: HttpClient) { }

    get(): Observable<ApiResponse<OrganizationDTO>> {
        return this.http.get<ApiResponse<OrganizationDTO>>(this.apiUrl);
    }

    update(entity: OrganizationDTO): Observable<ApiResponse<OrganizationDTO>> {
        return this.http.put<ApiResponse<OrganizationDTO>>(this.apiUrl, entity);
    }

    completeSetup(): Observable<ApiResponse<boolean>> {
        return this.http.put<ApiResponse<boolean>>(`${this.apiUrl}/${APIRoutes.CompleteSetup}`, {});
    }
}
