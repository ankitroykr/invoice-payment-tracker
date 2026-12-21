import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MsalService } from '@azure/msal-angular';
import { switchMap } from 'rxjs';
import { environment } from '../../environments/environment';

/** Adds the signed-in user's access token to calls to the API. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  // The trailing slash stops a look-alike host, such as localhost:7160.example.com, from matching.
  if (!request.url.startsWith(`${environment.apiUrl}/api/`)) {
    return next(request);
  }

  return inject(MsalService)
    .acquireTokenSilent({ scopes: [environment.auth.apiScope] })
    .pipe(
      switchMap((result) =>
        next(request.clone({ setHeaders: { Authorization: `Bearer ${result.accessToken}` } })),
      ),
    );
};
