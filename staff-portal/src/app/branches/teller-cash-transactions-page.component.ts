import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { PaginationComponent } from '../shared/pagination.component';
import { TellerSessionsPageComponent } from './teller-sessions-page.component';

@Component({
  selector: 'app-teller-cash-transactions-page',
  imports: [DatePipe, IdentifierDisplayComponent, PaginationComponent, RouterLink],
  templateUrl: './teller-cash-transactions-page.component.html',
})
export class TellerCashTransactionsPageComponent extends TellerSessionsPageComponent {}
