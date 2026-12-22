import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MsalService } from '@azure/msal-angular';
import { InteractionRequiredAuthError } from '@azure/msal-browser';
import { Observable, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { authInterceptor } from './auth-interceptor';

describe('authInterceptor', () => {
  const apiUrl = `${environment.apiUrl}/api/customers`;
  const acquireTokenSilent = vi.fn<() => Observable<{ accessToken: string }>>();
  const acquireTokenRedirect = vi.fn(() => of(undefined));

  beforeEach(() => {
    acquireTokenSilent.mockReset();
    acquireTokenSilent.mockReturnValue(of({ accessToken: 'test-token' }));
    acquireTokenRedirect.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: MsalService, useValue: { acquireTokenSilent, acquireTokenRedirect } },
      ],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should add the access token to calls to the API', () => {
    // Arrange
    const http = TestBed.inject(HttpClient);
    const httpTesting = TestBed.inject(HttpTestingController);

    // Act
    http.get(apiUrl).subscribe();

    // Assert
    const request = httpTesting.expectOne(apiUrl);
    expect(request.request.headers.get('Authorization')).toBe('Bearer test-token');
    expect(acquireTokenSilent).toHaveBeenCalledWith({ scopes: [environment.auth.apiScope] });
  });

  it('should leave calls to other sites without a token', () => {
    // Arrange
    const http = TestBed.inject(HttpClient);
    const httpTesting = TestBed.inject(HttpTestingController);
    const url = 'https://example.com/api/customers';

    // Act
    http.get(url).subscribe();

    // Assert
    const request = httpTesting.expectOne(url);
    expect(request.request.headers.has('Authorization')).toBe(false);
    expect(acquireTokenSilent).not.toHaveBeenCalled();
  });

  it('should send the user to sign in when a token needs them to act', () => {
    // Arrange
    acquireTokenSilent.mockReturnValue(
      throwError(() => new InteractionRequiredAuthError('login_required', 'test-correlation-id')),
    );
    const http = TestBed.inject(HttpClient);
    const httpTesting = TestBed.inject(HttpTestingController);

    // Act
    http.get(apiUrl).subscribe();

    // Assert
    expect(acquireTokenRedirect).toHaveBeenCalledWith({ scopes: [environment.auth.apiScope] });
    httpTesting.expectNone(apiUrl);
  });

  it('should pass on other token errors without sending the user to sign in', () => {
    // Arrange
    const error = new Error('Network down');
    acquireTokenSilent.mockReturnValue(throwError(() => error));
    const http = TestBed.inject(HttpClient);
    const httpTesting = TestBed.inject(HttpTestingController);
    let received: unknown;

    // Act
    http.get(apiUrl).subscribe({ error: (value: unknown) => (received = value) });

    // Assert
    expect(received).toBe(error);
    expect(acquireTokenRedirect).not.toHaveBeenCalled();
    httpTesting.expectNone(apiUrl);
  });
});
