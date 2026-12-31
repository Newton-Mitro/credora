import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AppIconComponent } from '../shared/app-icon.component';
import { PolicyHistoryComponent } from '../shared/policy-history.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ShareProductsPageComponent } from './share-products-page.component';

@Component({
  selector: 'app-share-product-edit-page',
  imports: [FormsModule, RouterLink, AppIconComponent, PolicyHistoryComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './share-product-edit-page.component.html',
})
export class ShareProductEditPageComponent extends ShareProductsPageComponent {
  protected previewUnitValue(): string {
    const unitValue = Number(this.draft.unitValue);
    return Number.isFinite(unitValue) ? unitValue.toFixed(4) : '—';
  }
}
