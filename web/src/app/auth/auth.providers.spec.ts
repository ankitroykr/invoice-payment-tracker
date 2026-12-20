import { TestBed } from '@angular/core/testing';
import { MSAL_INSTANCE } from '@azure/msal-angular';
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
});
