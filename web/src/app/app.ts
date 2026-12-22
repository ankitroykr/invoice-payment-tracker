import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MsalService } from '@azure/msal-angular';
import { AccountInfo, BrowserAuthError, BrowserAuthErrorCodes } from '@azure/msal-browser';
import { environment } from '../environments/environment';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly msal = inject(MsalService);

  // undefined until MSAL has checked for a sign-in, null when nobody is signed in.
  protected readonly account = signal<AccountInfo | null | undefined>(undefined);
  protected readonly signingIn = signal(false);
  protected readonly signInFailed = signal(false);
  protected readonly signingOut = signal(false);
  protected readonly signOutFailed = signal(false);

  ngOnInit(): void {
    this.msal.handleRedirectObservable().subscribe({
      next: (result) => {
        if (result) {
          this.msal.instance.setActiveAccount(result.account);
        }
        this.account.set(this.msal.instance.getActiveAccount());
      },
      error: (error: unknown) => {
        console.error('Could not finish signing in.', error);
        this.signInFailed.set(true);
        this.account.set(this.msal.instance.getActiveAccount());
      },
    });
  }

  protected signIn(): void {
    if (this.signingIn()) {
      return;
    }

    this.signingIn.set(true);
    this.signInFailed.set(false);
    this.msal.loginRedirect({ scopes: [environment.auth.apiScope] }).subscribe({
      error: (error: unknown) => {
        this.signingIn.set(false);

        // MSAL reports this when the user comes back with the browser's Back button.
        if (
          error instanceof BrowserAuthError &&
          error.errorCode === BrowserAuthErrorCodes.userCancelled
        ) {
          return;
        }

        console.error('Could not start signing in.', error);
        this.signInFailed.set(true);
      },
    });
  }

  protected signOut(account: AccountInfo): void {
    if (this.signingOut()) {
      return;
    }

    this.signingOut.set(true);
    this.msal.logoutRedirect({ account }).subscribe({
      error: (error: unknown) => {
        console.error('Could not sign out.', error);
        // MSAL stays locked after a failed sign-out until the page reloads.
        this.signOutFailed.set(true);
      },
    });
  }
}
