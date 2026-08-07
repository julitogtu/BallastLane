import { Component } from '@angular/core';

// Never actually renders: the routes that use this always resolve via a canActivate guard
// that returns a UrlTree (homeRedirectGuard). It exists only because the Router requires a
// component reference for a routable path.
@Component({
  selector: 'app-redirect',
  template: ''
})
export class Redirect {}
