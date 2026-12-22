import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MsalService } from '@azure/msal-angular';
import { BrowserAuthError, BrowserAuthErrorCodes } from '@azure/msal-browser';
import { NEVER, Observable, of, throwError } from 'rxjs';
import { environment } from '../environments/environment';
import { App } from './app';

describe('App', () => {
  const account = { name: 'Test User', username: 'test.user@example.com' };
  const loginRedirect = vi.fn(() => of(undefined));
  const logoutRedirect = vi.fn(() => of(undefined));
  const handleRedirectObservable = vi.fn<() => Observable<{ account: object } | null>>();
  let activeAccount: object | null;

  beforeEach(async () => {
    activeAccount = null;
    loginRedirect.mockClear();
    logoutRedirect.mockClear();
    handleRedirectObservable.mockReturnValue(of(null));
    const instance = {
      getActiveAccount: () => activeAccount,
      setActiveAccount: (value: object | null) => (activeAccount = value),
    };
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        {
          provide: MsalService,
          useValue: { handleRedirectObservable, instance, loginRedirect, logoutRedirect },
        },
      ],
    }).compileComponents();
  });

  it('should create the app', () => {
    // Arrange
    const fixture = TestBed.createComponent(App);

    // Act
    const app = fixture.componentInstance;

    // Assert
    expect(app).toBeTruthy();
  });

  it('should show the app name in the header', async () => {
    // Arrange
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(compiled.querySelector('header')?.textContent).toContain('Invoice Tracker');
  });

  it('should show the current page in the main area', async () => {
    // Arrange
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(compiled.querySelector('main router-outlet')).not.toBeNull();
  });

  it('should link to the customers page when signed in', async () => {
    // Arrange
    activeAccount = account;
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    const link = compiled.querySelector('header nav a');
    expect(link?.textContent ?? '').toContain('Customers');
    expect(link?.getAttribute('href')).toBe('/customers');
  });

  it('should not show the navigation when signed out', async () => {
    // Arrange
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(compiled.querySelector('header nav')).toBeNull();
  });

  it('should start signing in when Sign in is clicked', async () => {
    // Arrange
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = compiled.querySelector<HTMLButtonElement>('header button');

    // Act
    button?.click();

    // Assert
    expect(button?.textContent).toContain('Sign in');
    expect(loginRedirect).toHaveBeenCalledExactlyOnceWith({
      scopes: [environment.auth.apiScope],
    });
  });

  it('should show the name after returning from Microsoft', async () => {
    // Arrange
    handleRedirectObservable.mockReturnValue(of({ account }));
    const fixture = TestBed.createComponent(App);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header');

    // Act
    await fixture.whenStable();

    // Assert
    expect(activeAccount).toBe(account);
    expect(header?.textContent).toContain('Test User');
    expect(header?.querySelector('button')?.textContent).not.toContain('Sign in');
  });

  it('should still show the name after a page refresh', async () => {
    // Arrange
    activeAccount = account;
    const fixture = TestBed.createComponent(App);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header');

    // Act
    await fixture.whenStable();

    // Assert
    expect(header?.textContent).toContain('Test User');
  });

  it('should offer Sign in again when signing in fails', async () => {
    // Arrange
    const failure = new Error('cancelled');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    handleRedirectObservable.mockReturnValue(throwError(() => failure));
    const fixture = TestBed.createComponent(App);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header');

    // Act
    await fixture.whenStable();

    // Assert
    expect(consoleError).toHaveBeenCalledWith('Could not finish signing in.', failure);
    expect(header?.querySelector('[role="alert"]')?.textContent).toContain(
      "We couldn't sign you in.",
    );
    expect(header?.querySelector('button')?.textContent).toContain('Sign in');
    consoleError.mockRestore();
  });

  it('should say so when sign-in cannot start, and clear the message on retry', async () => {
    // Arrange
    const failure = new Error('network_error');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    loginRedirect.mockReturnValueOnce(throwError(() => failure)).mockReturnValueOnce(NEVER);
    const fixture = TestBed.createComponent(App);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header');
    await fixture.whenStable();

    // Act
    header?.querySelector('button')?.click();
    await fixture.whenStable();
    const messageAfterFailure = header?.querySelector('[role="alert"]')?.textContent ?? '';
    header?.querySelector('button')?.click();
    await fixture.whenStable();

    // Assert
    expect(messageAfterFailure).toContain("We couldn't sign you in.");
    expect(header?.querySelector('[role="alert"]')).toBeNull();
    expect(loginRedirect).toHaveBeenCalledTimes(2);
    expect(consoleError).toHaveBeenCalledWith('Could not start signing in.', failure);
    consoleError.mockRestore();
  });

  it('should start signing in only once when Sign in is double-clicked', async () => {
    // Arrange
    loginRedirect.mockReturnValueOnce(NEVER);
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = compiled.querySelector<HTMLButtonElement>('header button');

    // Act
    button?.click();
    button?.click();
    await fixture.whenStable();

    // Assert
    expect(loginRedirect).toHaveBeenCalledOnce();
    expect(button?.disabled).toBe(true);
  });

  it('should offer Sign in without a message after going back from Microsoft', async () => {
    // Arrange
    const cancelled = new BrowserAuthError(BrowserAuthErrorCodes.userCancelled, '');
    loginRedirect.mockReturnValueOnce(throwError(() => cancelled));
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = compiled.querySelector<HTMLButtonElement>('header button');

    // Act
    button?.click();
    await fixture.whenStable();

    // Assert
    expect(compiled.querySelector('[role="alert"]')).toBeNull();
    expect(button?.disabled).toBe(false);
  });

  it('should sign out the current account when Sign out is clicked', async () => {
    // Arrange
    activeAccount = account;
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = compiled.querySelector<HTMLButtonElement>('header button');

    // Act
    button?.click();

    // Assert
    expect(button?.textContent ?? '').toContain('Sign out');
    expect(logoutRedirect).toHaveBeenCalledExactlyOnceWith({ account });
  });

  it('should sign out only once when Sign out is double-clicked', async () => {
    // Arrange
    logoutRedirect.mockReturnValueOnce(NEVER);
    activeAccount = account;
    const fixture = TestBed.createComponent(App);
    const compiled = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = compiled.querySelector<HTMLButtonElement>('header button');

    // Act
    button?.click();
    button?.click();
    await fixture.whenStable();

    // Assert
    expect(logoutRedirect).toHaveBeenCalledOnce();
    expect(button?.disabled).toBe(true);
  });

  it('should say so and offer a refresh when signing out fails', async () => {
    // Arrange
    const failure = new Error('network_error');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    logoutRedirect.mockReturnValueOnce(throwError(() => failure));
    activeAccount = account;
    const fixture = TestBed.createComponent(App);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header');
    await fixture.whenStable();

    // Act
    header?.querySelector('button')?.click();
    await fixture.whenStable();

    // Assert
    expect(header?.textContent).toContain("We couldn't finish signing you out.");
    expect(header?.textContent).not.toContain('Test User');
    expect(header?.querySelector('button')).toBeNull();
    expect(header?.querySelector('a')?.getAttribute('href')).toBe('/');
    expect(consoleError).toHaveBeenCalledWith('Could not sign out.', failure);
    consoleError.mockRestore();
  });
});
