// ── Bootstrap ────────────────────────────────────────────────
// Entry point — bootstraps the Angular app with the root component and config
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err)); // logs startup errors to the browser console
