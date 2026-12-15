import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { LanguageService } from './language.service';

/** Paginator labels in the interface language. */
@Injectable()
export class PaginatorIntlService extends MatPaginatorIntl {
  constructor(private language: LanguageService) {
    super();
    this.itemsPerPageLabel = language.translate('common.rowsPerPage');
    this.nextPageLabel = language.translate('common.nextPage');
    this.previousPageLabel = language.translate('common.previousPage');
    this.firstPageLabel = language.translate('common.firstPage');
    this.lastPageLabel = language.translate('common.lastPage');
  }

  override getRangeLabel = (page: number, pageSize: number, length: number): string => {
    if (length === 0) return this.language.translate('common.range', { from: 0, to: 0, total: 0 });
    const from = page * pageSize + 1;
    const to = Math.min(length, (page + 1) * pageSize);
    return this.language.translate('common.range', { from, to, total: length });
  };
}
