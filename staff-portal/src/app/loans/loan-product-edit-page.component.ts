import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AppIconComponent } from '../shared/app-icon.component';
import { PolicyHistoryComponent } from '../shared/policy-history.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { LoanProductsPageComponent } from './loan-products-page.component';

@Component({
  selector: 'app-loan-product-edit-page',
  imports: [FormsModule, RouterLink, AppIconComponent, PolicyHistoryComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './loan-product-edit-page.component.html',
})
export class LoanProductEditPageComponent extends LoanProductsPageComponent {}
