import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PolicyHistoryComponent } from '../shared/policy-history.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { DepositProductsPageComponent } from './deposit-products-page.component';

@Component({
  selector: 'app-deposit-product-edit-page',
  imports: [FormsModule, RouterLink, PolicyHistoryComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './deposit-product-edit-page.component.html',
})
export class DepositProductEditPageComponent extends DepositProductsPageComponent {}
