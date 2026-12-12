import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { BranchesPageComponent } from './branches-page.component';

@Component({
  selector: 'app-branch-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './branch-create-page.component.html',
})
export class BranchCreatePageComponent extends BranchesPageComponent {}
