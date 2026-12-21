import { TestBed } from '@angular/core/testing';
import { MSAL_INSTANCE, MSAL_INTERCEPTOR_CONFIG } from '@azure/msal-angular';
import { environment } from '../../environments/environment';
import { provideAuth } from './auth.providers';

describe('provideAuth', () => {
  it('should set up MSAL with the client ID from the environment', () => {
    // Arrange
    TestBed.configureTestingModule({ providers: [provideAuth()] });

    // Act
    const instance = TestBed.inject(MSAL_INSTANCE);

    // Assert
    expect(instance.getConfiguration().auth.clientId).toBe(environment.auth.clientId);
  });

  it('should ask for the API scope on calls to the API', () => {
    // Arrange
    TestBed.configureTestingModule({ providers: [provideAuth()] });

    // Act
    const config = TestBed.inject(MSAL_INTERCEPTOR_CONFIG);

    // Assert
    expect(config.protectedResourceMap.get(`${environment.apiUrl}/api/*`)).toEqual([environment.auth.apiScope]);
  });
});
