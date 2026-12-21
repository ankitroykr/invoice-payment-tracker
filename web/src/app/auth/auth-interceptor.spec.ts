import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MsalService } from '@azure/msal-angular';
import { of } from 'rxjs';
import { environment } from '../../environments/environment';
import { authInterceptor } from './auth-interceptor';

describe('authInterceptor', () => {
  const acquireTokenSilent = vi.fn(() => of({ accessToken: 'test-token' }));

  beforeEach(() => {
    acquireTokenSilent.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: MsalService, useValue: { acquireTokenSilent } },
      ],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should add the access token to calls to the API', () => {
    // Arrange
    const http = TestBed.inject(HttpClient);
    const httpTesting = TestBed.inject(HttpTestingController);
    const url = `${environment.apiUrl}/api/customers`;

    // Act
    http.get(url).subscribe();

    // Assert
    const request = httpTesting.expectOne(url);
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
});
