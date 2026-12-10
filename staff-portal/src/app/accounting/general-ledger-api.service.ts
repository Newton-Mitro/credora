import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface GeneralLedgerEntry {
  id: string;
  journalVoucherId: string;
  transactionDate: string;
  postingDate: string;
  voucherDescription: string;
  reference: string | null;
  currencyCode: string;
  accountCode: string;
  accountName: string;
  side: string;
  amount: string;
}

export interface GeneralLedgerPage {
  entries: PagedResult<GeneralLedgerEntry>;
  totalDebits: string;
  totalCredits: string;
}

@Injectable({ providedIn: 'root' })
export class GeneralLedgerApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/general-ledger';

  listPage(
    page: number,
    pageSize: number,
    filters: { fromDate: string; toDate: string; search: string },
  ): Observable<GeneralLedgerPage> {
    const params: Record<string, string | number> = { page, pageSize };
    if (filters.fromDate) params['fromDate'] = filters.fromDate;
    if (filters.toDate) params['toDate'] = filters.toDate;
    if (filters.search.trim()) params['search'] = filters.search.trim();
    return this.http.get<GeneralLedgerPage>(`${this.baseUrl}/paged`, { params });
  }
}
