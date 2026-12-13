import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PaginationComponent } from '../shared/pagination.component';
import { TellerSessionsPageComponent } from './teller-sessions-page.component';

@Component({
  selector: 'app-teller-cash-transactions-page',
  imports: [DatePipe, PaginationComponent, RouterLink],
  templateUrl: './teller-cash-transactions-page.component.html',
})
export class TellerCashTransactionsPageComponent extends TellerSessionsPageComponent {}
