import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, CanActivateFn, RouterStateSnapshot } from '@angular/router';
import { MsalService } from '@azure/msal-angular';
import { firstValueFrom, Observable, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { authGuard } from './auth-guard';

describe('authGuard', () => {
  const executeGuard: CanActivateFn = (...guardParameters) =>
    TestBed.runInInjectionContext(() => authGuard(...guardParameters));
  const route = {} as ActivatedRouteSnapshot;
  const state = { url: '/customers' } as RouterStateSnapshot;
  const initialize = vi.fn<() => Observable<void>>();
  const handleRedirectObservable = vi.fn(() => of(null));
  const loginRedirect = vi.fn(() => of(undefined));
  let accounts: object[];

  beforeEach(() => {
    accounts = [];
    initialize.mockReset();
    initialize.mockReturnValue(of(undefined));
    handleRedirectObservable.mockClear();
    loginRedirect.mockClear();
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MsalService,
          useValue: {
            initialize,
            handleRedirectObservable,
            loginRedirect,
            instance: { getAllAccounts: () => accounts },
          },
        },
      ],
    });
  });

  it('should be created', () => {
    expect(executeGuard).toBeTruthy();
  });

  it('should let a signed-in user through', async () => {
    // Arrange
    accounts = [{ username: 'test.user@example.com' }];

    // Act
    const result = await firstValueFrom(executeGuard(route, state) as Observable<boolean>);

    // Assert
    expect(result).toBe(true);
    expect(loginRedirect).not.toHaveBeenCalled();
  });

  it('should send a signed-out user to sign in and back to the page they wanted', async () => {
    // Act
    const result = await firstValueFrom(executeGuard(route, state) as Observable<boolean>);

    // Assert
    expect(result).toBe(false);
    expect(loginRedirect).toHaveBeenCalledWith({
      scopes: [environment.auth.apiScope],
      redirectStartPage: `${window.location.origin}/customers`,
    });
  });

  it('should block and log when the sign-in check fails', async () => {
    // Arrange
    const failure = new Error('MSAL not ready');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    initialize.mockReturnValue(throwError(() => failure));

    // Act
    const result = await firstValueFrom(executeGuard(route, state) as Observable<boolean>);

    // Assert
    expect(result).toBe(false);
    expect(loginRedirect).not.toHaveBeenCalled();
    expect(consoleError).toHaveBeenCalledWith('Could not check the sign-in.', failure);
    consoleError.mockRestore();
  });
});
