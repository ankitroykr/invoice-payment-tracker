import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MsalService } from '@azure/msal-angular';
import { NEVER, of } from 'rxjs';
import { routes } from './app.routes';
import { authGuard } from './auth/auth-guard';
import { CustomerApi } from './customers/customer-api';
import { CustomerList } from './customers/customer-list/customer-list';

describe('routes', () => {
  it('should show the customers page at /customers', async () => {
    // Arrange
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        { provide: CustomerApi, useValue: { list: () => NEVER } },
        {
          provide: MsalService,
          useValue: {
            initialize: () => of(undefined),
            handleRedirectObservable: () => of(null),
            instance: { getAllAccounts: () => [{ username: 'test.user@example.com' }] },
          },
        },
      ],
    });
    const harness = await RouterTestingHarness.create();

    // Act
    const page = await harness.navigateByUrl('/customers', CustomerList);

    // Assert
    expect(page).toBeInstanceOf(CustomerList);
  });

  it('should only let signed-in users open the customers page', () => {
    // Act
    const customers = routes.find((route) => route.path === 'customers');

    // Assert
    expect(customers?.canActivate ?? []).toContain(authGuard);
  });
});
