import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface Branch {
  id: string;
  code: string;
  name: string;
  address: string | null;
  phone: string | null;
  isActive: boolean;
}

export interface CreateBranchPayload {
  code: string;
  name: string;
  address: string | null;
  phone: string | null;
}

@Injectable({ providedIn: 'root' })
export class BranchesApiService {
  private readonly http = inject(HttpClient);

  list(): Observable<Branch[]> {
    return this.http.get<Branch[]>('/api/v1/branches');
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<Branch>> {
    return this.http.get<PagedResult<Branch>>('/api/v1/branches/paged', {
      params: { page, pageSize },
    });
  }

  create(payload: CreateBranchPayload): Observable<Branch> {
    return this.http.post<Branch>('/api/v1/branches', payload);
  }
}
