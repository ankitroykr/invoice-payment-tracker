import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import {
  MSAL_INSTANCE,
  MSAL_INTERCEPTOR_CONFIG,
  MsalBroadcastService,
  MsalInterceptorConfiguration,
  MsalService,
} from '@azure/msal-angular';
import { InteractionType, IPublicClientApplication, PublicClientApplication } from '@azure/msal-browser';
import { environment } from '../../environments/environment';

/** Sets up Microsoft sign-in for the whole app. */
export function provideAuth(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: MSAL_INSTANCE, useFactory: createMsalInstance },
    { provide: MSAL_INTERCEPTOR_CONFIG, useFactory: createInterceptorConfig },
    MsalService,
    MsalBroadcastService,
  ]);
}

function createMsalInstance(): IPublicClientApplication {
  return new PublicClientApplication({
    auth: {
      clientId: environment.auth.clientId,
      authority: environment.auth.authority,
      redirectUri: '/redirect',
      postLogoutRedirectUri: '/',
    },
  });
}

// MSAL matches addresses strictly, so the bare API address would match nothing.
function createInterceptorConfig(): MsalInterceptorConfiguration {
  return {
    interactionType: InteractionType.Redirect,
    protectedResourceMap: new Map([[`${environment.apiUrl}/api/*`, [environment.auth.apiScope]]]),
  };
}
