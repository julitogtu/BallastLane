import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

// A relative, same-origin prefix by default so the Angular dev-server proxy (proxy.conf.json)
// can forward calls to the backend without any CORS configuration changes.
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => environment.apiBaseUrl
});
