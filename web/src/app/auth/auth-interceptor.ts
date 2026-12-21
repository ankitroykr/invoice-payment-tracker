import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MsalService } from '@azure/msal-angular';
import { InteractionRequiredAuthError } from '@azure/msal-browser';
import { catchError, EMPTY, switchMap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';

/** Adds the signed-in user's access token to calls to the API. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  // The trailing slash stops a look-alike host, such as localhost:7160.example.com, from matching.
  if (!request.url.startsWith(`${environment.apiUrl}/api/`)) {
    return next(request);
  }

  const msal = inject(MsalService);
  const tokenRequest = { scopes: [environment.auth.apiScope] };

  return msal.acquireTokenSilent(tokenRequest).pipe(
    catchError((error: unknown) =>
      error instanceof InteractionRequiredAuthError
        ? // The page leaves for the sign-in page, so the call is dropped.
          msal.acquireTokenRedirect(tokenRequest).pipe(switchMap(() => EMPTY))
        : throwError(() => error),
    ),
    switchMap((result) =>
      next(request.clone({ setHeaders: { Authorization: `Bearer ${result.accessToken}` } })),
    ),
  );
};
