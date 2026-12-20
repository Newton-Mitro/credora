import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { FormValidationService } from './form-validation.service';

export const formValidationInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/v1/')) return next(request);

  const validation = inject(FormValidationService);
  const submittedForm = validation.claimSubmittedForm();
  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        validation.applyServerErrors(submittedForm, error.error);
      }
      return throwError(() => error);
    }),
  );
};
