import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { DepositAccountsPageComponent } from './deposit-accounts-page.component';

@Component({
  selector: 'app-deposit-account-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent],
  templateUrl: './deposit-account-create-page.component.html',
})
export class DepositAccountCreatePageComponent extends DepositAccountsPageComponent {}
