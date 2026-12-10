import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CheckboxFieldComponent } from '../shared/forms/checkbox-field.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { StaffAccessPageComponent } from './staff-access-page.component';

@Component({
  selector: 'app-role-create-page',
  imports: [FormsModule, RouterLink, CheckboxFieldComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './role-create-page.component.html',
})
export class RoleCreatePageComponent extends StaffAccessPageComponent {
  protected setPermission(permission: string, checked: boolean): void {
    this.rolePermissions.update((items) =>
      checked ? [...new Set([...items, permission])] : items.filter((item) => item !== permission),
    );
  }
}
