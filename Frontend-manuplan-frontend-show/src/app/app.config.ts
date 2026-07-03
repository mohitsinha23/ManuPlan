import { ApplicationConfig, provideBrowserGlobalErrorListeners, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';

import { routes } from './app.routes';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import {provideTransloco} from '@jsverse/transloco';
import {isDevMode} from '@angular/core';
import {TranslocoHttpLoader} from './core/language/transloco-loader';

// ── App Configuration ────────────────────────────────────────
// Central app configuration — registers all app-wide providers in one place
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(), // catches unhandled JS errors globally
    // Coalesces multiple change-detection events into one for better performance
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes), // wires up the route table defined in app.routes.ts
    // Registers authInterceptor globally so every HTTP request gets a JWT header
    provideHttpClient(withInterceptors([authInterceptor])),
    // Transloco i18n setup — supports all 22 scheduled Indian languages
    provideTransloco({
      config: {
        availableLangs: [
          'en','hi','bn','te','mr','ta','gu','kn','ml','pa',
          'or','as','ur','ne','mai','kok','doi','ks','sd','sa',
          'mni','brx','sat'
        ],
        defaultLang: 'en',
        fallbackLang: 'en',
        reRenderOnLangChange: true, // re-renders all translated text when language switches
        missingHandler: {
          // Falls back to English instead of showing a raw translation key
          useFallbackTranslation: true,
        },
        prodMode: !isDevMode(), // disables dev warnings in production builds
      },
      loader: TranslocoHttpLoader, // fetches translation JSON files over HTTP
    })
  ],
};
