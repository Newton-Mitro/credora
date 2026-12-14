import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldOption, SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { CustomerType } from './customers-api.service';
import { CustomersPageComponent } from './customers-page.component';

@Component({
  selector: 'app-customer-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent, TextareaFieldComponent],
  templateUrl: './customer-create-page.component.html',
})
export class CustomerCreatePageComponent extends CustomersPageComponent {
  protected override readonly customerTypeOptions: readonly SelectFieldOption[] = [
    { label: 'Individual', value: CustomerType.Individual },
    { label: 'Organization', value: CustomerType.Organization },
  ];
}
