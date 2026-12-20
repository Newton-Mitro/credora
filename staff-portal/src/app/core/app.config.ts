import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideHotToastConfig } from '@ngxpert/hot-toast';
import { routes } from './app.routes';
import { authInterceptor } from '../auth/auth.interceptor';
import { formValidationInterceptor } from '../shared/forms/form-validation.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([formValidationInterceptor, authInterceptor])),
    provideHotToastConfig({ position: 'top-right', duration: 3500 }),
  ]
};
