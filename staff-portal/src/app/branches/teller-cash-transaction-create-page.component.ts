import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TellerSessionsPageComponent } from './teller-sessions-page.component';

@Component({
  selector: 'app-teller-cash-transaction-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './teller-cash-transaction-create-page.component.html',
})
export class TellerCashTransactionCreatePageComponent extends TellerSessionsPageComponent {}
