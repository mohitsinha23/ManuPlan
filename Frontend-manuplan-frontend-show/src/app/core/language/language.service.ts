import { Injectable, signal, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';

// ── Language Registry ─────────────────────────────────────────────
// All supported UI languages; 'as const' keeps the codes as string-literal types
export const LANGUAGES = [
  { code: 'en',  name: 'English',    native: 'English'        },
  { code: 'hi',  name: 'Hindi',      native: 'हिंदी'            },
  { code: 'bn',  name: 'Bengali',    native: 'বাংলা'           },
  { code: 'te',  name: 'Telugu',     native: 'తెలుగు'          },
  { code: 'mr',  name: 'Marathi',    native: 'मराठी'           },
  { code: 'ta',  name: 'Tamil',      native: 'தமிழ்'           },
  { code: 'gu',  name: 'Gujarati',   native: 'ગુજરાતી'         },
  { code: 'kn',  name: 'Kannada',    native: 'ಕನ್ನಡ'           },
  { code: 'ml',  name: 'Malayalam',  native: 'മലയാളം'          },
  { code: 'pa',  name: 'Punjabi',    native: 'ਪੰਜਾਬੀ'          },
  { code: 'or',  name: 'Odia',       native: 'ଓଡ଼ିଆ'           },
  { code: 'as',  name: 'Assamese',   native: 'অসমীয়া'         },
  { code: 'ur',  name: 'Urdu',       native: 'اردو'           },
  { code: 'ne',  name: 'Nepali',     native: 'नेपाली'          },
  { code: 'mai', name: 'Maithili',   native: 'मैथिली'          },
  { code: 'kok', name: 'Konkani',    native: 'कोंकणी'          },
  { code: 'doi', name: 'Dogri',      native: 'डोगरी'           },
  { code: 'ks',  name: 'Kashmiri',   native: 'کٲشُر'          },
  { code: 'sd',  name: 'Sindhi',     native: 'سنڌي'           },
  { code: 'sa',  name: 'Sanskrit',   native: 'संस्कृतम्'       },
  { code: 'mni', name: 'Manipuri',   native: 'মেইতেই'          },
  { code: 'brx', name: 'Bodo',       native: 'बड़ो'            },
  { code: 'sat', name: 'Santali',    native: 'ᱥᱟᱱᱛᱟᱲᱤ'      },
] as const;

// Derived union type of all valid language codes (e.g. 'en' | 'hi' | 'bn' | ...)
export type AppLang = typeof LANGUAGES[number]['code'];

const STORAGE_KEY = 'manuplan.lang'; // localStorage key for persisting the user's choice

// Guards against arbitrary strings being stored or applied as a language
function isValidLang(v: string): v is AppLang {
  return (LANGUAGES as readonly { code: string }[]).some(l => l.code === v);
}

@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly transloco = inject(TranslocoService); // drives translation pipe and service

  // Reactive signal; initialized from localStorage so the choice persists across reloads
  readonly activeLang = signal<AppLang>(this.loadFromStorage());

  constructor() {
    this.transloco.setActiveLang(this.activeLang()); // sync Transloco with the stored preference on startup
  }

  // ── Public API ────────────────────────────────────────────────────

  // Updates the signal, tells Transloco to swap translations, and persists the choice
  setLang(lang: AppLang): void {
    this.activeLang.set(lang);
    this.transloco.setActiveLang(lang);
    localStorage.setItem(STORAGE_KEY, lang); // persist across page reloads
  }

  // ── Private Helpers ───────────────────────────────────────────────

  // Falls back to English if nothing is stored or the stored value is no longer valid
  private loadFromStorage(): AppLang {
    const stored = localStorage.getItem(STORAGE_KEY);
    return stored && isValidLang(stored) ? stored : 'en'; // fallback if null
  }
}
