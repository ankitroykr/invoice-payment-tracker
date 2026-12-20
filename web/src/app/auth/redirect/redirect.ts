import { Component, OnInit, signal } from '@angular/core';
import { broadcastResponseToMainFrame } from '@azure/msal-browser/redirect-bridge';

@Component({
  selector: 'app-redirect',
  template: `
    <div class="mx-auto max-w-5xl px-4 py-6">
      @if (failed()) {
        <p>We couldn't sign you in.</p>
        <a class="underline" href="/">Go to the home page</a>
      } @else {
        <p>Signing you in...</p>
      }
    </div>
  `,
})
export class Redirect implements OnInit {
  protected readonly failed = signal(false);

  ngOnInit(): void {
    broadcastResponseToMainFrame().catch((error: unknown) => {
      console.error('Could not finish signing in.', error);
      this.failed.set(true);
    });
  }
}
