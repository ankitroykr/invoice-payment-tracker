import { inject } from '@angular/core';
import { CanActivateFn } from '@angular/router';
import { MsalService } from '@azure/msal-angular';
import { catchError, concatMap, map, of } from 'rxjs';
import { environment } from '../../environments/environment';

/** Lets signed-in users open the page and sends everyone else to sign in first. */
export const authGuard: CanActivateFn = (_route, state) => {
  const msal = inject(MsalService);

  return msal.initialize().pipe(
    // Finish any sign-in the user is coming back from before checking for an account.
    concatMap(() => msal.handleRedirectObservable()),
    concatMap(() => {
      if (msal.instance.getAllAccounts().length > 0) {
        return of(true);
      }

      return msal
        .loginRedirect({
          scopes: [environment.auth.apiScope],
          redirectStartPage: `${window.location.origin}${state.url}`,
        })
        .pipe(map(() => false));
    }),
    catchError((error: unknown) => {
      console.error('Could not check the sign-in.', error);
      return of(false);
    }),
  );
};
