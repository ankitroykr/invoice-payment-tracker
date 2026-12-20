import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { Redirect } from './app/auth/redirect/redirect';

// The return page runs without the app, so only one of them handles Microsoft's response.
const started =
  window.location.pathname === '/redirect'
    ? bootstrapApplication(Redirect)
    : bootstrapApplication(App, appConfig);

started.catch((err) => console.error(err));
