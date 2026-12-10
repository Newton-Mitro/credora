import { Component, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { LoanApplicationsPageComponent } from './loan-applications-page.component';

@Component({
  selector: 'app-loan-application-edit-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent, TextareaFieldComponent],
  templateUrl: './loan-application-edit-page.component.html',
})
export class LoanApplicationEditPageComponent extends LoanApplicationsPageComponent {
  protected readonly applicantOptions = computed(() =>
    this.customers().map((customer) => ({
      value: customer.id,
      label: this.customerLabel(customer),
    })),
  );
  protected readonly selectableProductOptions = computed(() =>
    this.loanProducts()
      .filter((product) => product.isActive || product.id === this.draft.loanProductId)
      .map((product) => ({
        value: product.id,
        label: `${this.productLabel(product)}${product.isActive ? '' : ' (inactive)'}`,
      })),
  );
}
