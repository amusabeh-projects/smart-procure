import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';

@Injectable({
    providedIn: 'root'
})
export class FileService {

    constructor(private http: HttpClient) { }

    /** Downloads a stored attachment with the signed-in user's token and opens the browser's save dialog. */
    download(path: string, fileName: string): void {
        // path looks like "api/v1/file/download/purchase-requests/<stored-name>"
        const relative = path.substring(path.indexOf('download/') + 'download/'.length);
        this.http.get(`${environment.fileDownloadURL}${relative}`, { responseType: 'blob' }).subscribe(blob => {
            const url = URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = fileName;
            a.click();
            URL.revokeObjectURL(url);
        });
    }
}
