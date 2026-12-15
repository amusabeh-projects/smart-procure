import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { DashboardSummaryDTO } from "../models/dashboard/dashboard-summary";

@Injectable({ providedIn: 'root' })
export class DashboardService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.Dashboard}`;

    constructor(private http: HttpClient) { }

    getSummary(): Observable<ApiResponse<DashboardSummaryDTO>> {
        return this.http.get<ApiResponse<DashboardSummaryDTO>>(`${this.apiUrl}/${APIRoutes.DashboardSummary}`);
    }
}
