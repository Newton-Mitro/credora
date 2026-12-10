import { Component, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { MembershipApplicationsPageComponent } from './membership-applications-page.component';

@Component({
  selector: 'app-membership-application-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent],
  templateUrl: './membership-application-create-page.component.html',
})
export class MembershipApplicationCreatePageComponent extends MembershipApplicationsPageComponent {
  protected readonly verifiedCustomerOptions = computed(() =>
    this.availableCustomers().map((customer) => ({
      value: customer.id,
      label: this.customerName(customer.id),
    })),
  );
}
