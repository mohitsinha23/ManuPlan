import {inject, Injectable} from '@angular/core';
import{Translation, TranslocoLoader} from '@jsverse/transloco';
import {HttpClient} from '@angular/common/http';

// Tells Transloco where to fetch translation JSON files at runtime
@Injectable({providedIn: 'root'})
export class TranslocoHttpLoader implements  TranslocoLoader{
    private http = inject(HttpClient); // provides HTTP GET for fetching JSON translation files

    // Loads /i18n/<lang>.json (e.g. /i18n/hi.json) when the active language changes
    getTranslation(lang: string)
    {
        return this.http.get<Translation>(`/i18n/${lang}.json`);
    }
}
