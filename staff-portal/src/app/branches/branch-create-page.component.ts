import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { BranchesPageComponent } from './branches-page.component';

@Component({
  selector: 'app-branch-create-page',
  imports: [FormsModule, RouterLink, TextFieldComponent],
  templateUrl: './branch-create-page.component.html',
})
export class BranchCreatePageComponent extends BranchesPageComponent {}
