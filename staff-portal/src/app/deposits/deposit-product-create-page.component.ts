import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { DepositProductsPageComponent } from './deposit-products-page.component';

@Component({
  selector: 'app-deposit-product-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './deposit-product-create-page.component.html',
})
export class DepositProductCreatePageComponent extends DepositProductsPageComponent {}
