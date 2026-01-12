import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, retry, timer, throwError } from 'rxjs';
import { NotificationService } from '../services/notification.service';
import { environment } from '../../environments/environment';

export const httpErrorInterceptor: HttpInterceptorFn = (req, next) => {
  const notificationService = inject(NotificationService);

  return next(req).pipe(
    // Retry failed requests (except POST to avoid duplicate submissions)
    retry({
      count: req.method === 'GET' ? environment.retryAttempts : 0,
      delay: (error, retryCount) => {
        if (error.status === 0 || error.status >= 500) {
          console.log(`Retrying request (attempt ${retryCount})...`);
          return timer(environment.retryDelay * retryCount);
        }
        return throwError(() => error);
      }
    }),
    catchError((error: HttpErrorResponse) => {
      let errorMessage = 'An unexpected error occurred';

      if (error.status === 0) {
        errorMessage = 'Unable to connect to the server. Please check your connection.';
      } else if (error.status === 400) {
        errorMessage = error.error?.error || 'Invalid request. Please check your input.';
      } else if (error.status === 401) {
        errorMessage = 'You are not authorized. Please log in.';
      } else if (error.status === 403) {
        errorMessage = 'You do not have permission to perform this action.';
      } else if (error.status === 404) {
        errorMessage = 'The requested resource was not found.';
      } else if (error.status === 429) {
        errorMessage = 'Too many requests. Please wait a moment and try again.';
      } else if (error.status >= 500) {
        errorMessage = 'Server error. Please try again later.';
      }

      // Show error notification (skip for 400 errors which are handled by forms)
      if (error.status !== 400) {
        notificationService.error(errorMessage);
      }

      console.error('HTTP Error:', {
        status: error.status,
        message: error.message,
        url: error.url
      });

      return throwError(() => error);
    })
  );
};
