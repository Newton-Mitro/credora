import { Component, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { LoanApplicationsPageComponent } from './loan-applications-page.component';

@Component({
  selector: 'app-loan-application-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent, TextareaFieldComponent],
  templateUrl: './loan-application-create-page.component.html',
})
export class LoanApplicationCreatePageComponent extends LoanApplicationsPageComponent {
  protected readonly applicantOptions = computed(() =>
    this.customers().map((customer) => ({
      value: customer.id,
      label: this.customerLabel(customer),
    })),
  );
  protected readonly activeProductOptions = computed(() =>
    this.loanProducts()
      .filter((product) => product.isActive)
      .map((product) => ({
        value: product.id,
        label: this.productLabel(product),
      })),
  );
}
