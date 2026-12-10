import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ShareProductsPageComponent } from './share-products-page.component';

@Component({
  selector: 'app-share-product-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './share-product-create-page.component.html',
})
export class ShareProductCreatePageComponent extends ShareProductsPageComponent {}
