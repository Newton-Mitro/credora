import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { LoanProductsPageComponent } from './loan-products-page.component';

@Component({
  selector: 'app-loan-product-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './loan-product-create-page.component.html',
})
export class LoanProductCreatePageComponent extends LoanProductsPageComponent {}
