import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PaginationComponent } from '../shared/pagination.component';
import { TellerSessionsPageComponent } from './teller-sessions-page.component';

@Component({
  selector: 'app-teller-transfers-page',
  imports: [DatePipe, PaginationComponent, RouterLink],
  templateUrl: './teller-transfers-page.component.html',
})
export class TellerTransfersPageComponent extends TellerSessionsPageComponent {}
