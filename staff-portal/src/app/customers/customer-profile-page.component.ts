import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AppIconComponent } from '../shared/app-icon.component';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { FileFieldComponent } from '../shared/forms/file-field.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { CustomersPageComponent } from './customers-page.component';

@Component({
  selector: 'app-customer-profile-page',
  imports: [DatePipe, FormsModule, RouterLink, AppIconComponent, IdentifierDisplayComponent, FileFieldComponent, SelectFieldComponent, TextFieldComponent, TextareaFieldComponent],
  templateUrl: './customers-page.component.html',
})
export class CustomerProfilePageComponent extends CustomersPageComponent {}
