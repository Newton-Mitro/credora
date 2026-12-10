import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { OrganizationsPageComponent } from './organizations-page.component';

@Component({
  selector: 'app-organization-create-page',
  imports: [FormsModule, RouterLink, TextFieldComponent],
  templateUrl: './organization-create-page.component.html',
})
export class OrganizationCreatePageComponent extends OrganizationsPageComponent {}
