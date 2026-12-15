import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { APIRoutes } from "../shared/constants/api-routes";
import { ApiResponse } from "../shared/models/response";
import { Observable } from "rxjs";
import { PagedResponseDTO } from "../shared/models/paged-response";
import { BaseService } from "../shared/services/base.service";
import { PagedQuery } from "../shared/models/paged-query";
import { UserDTO } from "../models/user/user";
import { ChangePasswordDTO, ProfileDTO } from "../models/user/user";

@Injectable({ providedIn: 'root' })
export class UserService extends BaseService {
    private readonly apiUrl = `${environment.baseUrl}/${APIRoutes.User}`;

    constructor(private http: HttpClient) {
        super();
    }

    getAll(PagedQuery: PagedQuery): Observable<ApiResponse<PagedResponseDTO<UserDTO[]>>> {
        const params = this.buildParams(PagedQuery);
        return this.http.get<ApiResponse<PagedResponseDTO<UserDTO[]>>>(this.apiUrl, { params });
    }

    getById(id: number): Observable<ApiResponse<UserDTO>> {
        return this.http.get<ApiResponse<UserDTO>>(`${this.apiUrl}/${id}`);
    }

    create(entity: UserDTO): Observable<ApiResponse<UserDTO>> {
        return this.http.post<ApiResponse<UserDTO>>(this.apiUrl, entity);
    }

    update(entity: UserDTO): Observable<ApiResponse<UserDTO>> {
        return this.http.put<ApiResponse<UserDTO>>(this.apiUrl, entity);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.apiUrl}/${id}`);
    }

    getProfile(): Observable<ApiResponse<ProfileDTO>> {
        return this.http.get<ApiResponse<ProfileDTO>>(`${this.apiUrl}/${APIRoutes.Profile}`);
    }

    updateProfile(dto: ProfileDTO): Observable<ApiResponse<ProfileDTO>> {
        return this.http.put<ApiResponse<ProfileDTO>>(`${this.apiUrl}/${APIRoutes.Profile}`, dto);
    }

    changePassword(dto: ChangePasswordDTO): Observable<ApiResponse<boolean>> {
        return this.http.put<ApiResponse<boolean>>(`${this.apiUrl}/${APIRoutes.ChangePassword}`, dto);
    }
}
