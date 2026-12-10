import { Component, Input } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  faAddressCard,
  faArrowRight,
  faBars,
  faBookOpen,
  faBuilding,
  faChartColumn,
  faCheck,
  faCircleHalfStroke,
  faClock,
  faCoins,
  faEnvelope,
  faEye,
  faEyeSlash,
  faFileCircleCheck,
  faHouse,
  faLocationDot,
  faLock,
  faMagnifyingGlass,
  faMoon,
  faPalette,
  faPlus,
  faRightFromBracket,
  faStar,
  faSun,
  faUser,
  faUserCheck,
  faUserGroup,
  faUsers,
  faXmark,
} from '@fortawesome/free-solid-svg-icons';

const icons = {
  addressCard: faAddressCard,
  arrowRight: faArrowRight,
  bars: faBars,
  bookOpen: faBookOpen,
  building: faBuilding,
  chartColumn: faChartColumn,
  check: faCheck,
  halfCircle: faCircleHalfStroke,
  clock: faClock,
  coins: faCoins,
  envelope: faEnvelope,
  eye: faEye,
  eyeSlash: faEyeSlash,
  fileCheck: faFileCircleCheck,
  house: faHouse,
  location: faLocationDot,
  lock: faLock,
  search: faMagnifyingGlass,
  moon: faMoon,
  palette: faPalette,
  plus: faPlus,
  signOut: faRightFromBracket,
  star: faStar,
  sun: faSun,
  user: faUser,
  userCheck: faUserCheck,
  userGroup: faUserGroup,
  users: faUsers,
  close: faXmark,
} as const;

export type AppIconName = keyof typeof icons;

@Component({
  selector: 'app-icon',
  imports: [FaIconComponent],
  template: '<fa-icon [icon]="icons[name]" [fixedWidth]="true" aria-hidden="true" focusable="false"></fa-icon>',
})
export class AppIconComponent {
  @Input({ required: true }) name!: AppIconName;

  protected readonly icons = icons;
}
