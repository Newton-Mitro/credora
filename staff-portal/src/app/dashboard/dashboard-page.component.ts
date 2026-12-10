import { Component } from '@angular/core';
import { AppIconComponent, AppIconName } from '../shared/app-icon.component';

@Component({
  selector: 'app-dashboard-page',
  imports: [AppIconComponent],
  templateUrl: './dashboard-page.component.html',
})
export class DashboardPageComponent {
  protected readonly metrics: { label: string; icon: AppIconName; caption: string }[] = [
    { label: 'Organizations', icon: 'building', caption: 'Registered' },
    { label: 'Branches', icon: 'location', caption: 'Across organizations' },
    { label: 'Customers', icon: 'addressCard', caption: 'Profiles created' },
    { label: 'Members', icon: 'userCheck', caption: 'Active memberships' },
  ];

  protected readonly setupSteps = [
    {
      title: 'Configure organization profile',
      description: 'Add your organization details and settings',
    },
    {
      title: 'Add branches and service centers',
      description: 'Organize your locations and teams',
    },
    {
      title: 'Invite staff and assign access',
      description: 'Set up roles for your organization',
    },
  ];
}
