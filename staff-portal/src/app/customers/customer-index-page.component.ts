import { Component } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { PaginationComponent } from '../shared/pagination.component';
import { CustomersPageComponent } from './customers-page.component';

@Component({
  selector: 'app-customer-index-page',
  imports: [DatePipe, FormsModule, RouterLink, AppIconComponent, PaginationComponent, TextFieldComponent],
  templateUrl: './customer-index-page.component.html',
})
export class CustomerIndexPageComponent extends CustomersPageComponent {}
