import { Routes } from '@angular/router';
import { anonymousGuard, authGuard, homeRedirectGuard } from './core/auth/auth.guard';
import { Redirect } from './shared/redirect/redirect';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    component: Redirect,
    canActivate: [homeRedirectGuard]
  },
  {
    path: 'register',
    title: 'Register',
    canActivate: [anonymousGuard],
    loadComponent: () => import('./features/auth/register/register').then((m) => m.Register)
  },
  {
    path: 'login',
    title: 'Login',
    canActivate: [anonymousGuard],
    loadComponent: () => import('./features/auth/login/login').then((m) => m.Login)
  },
  {
    path: 'tasks',
    title: 'My Tasks',
    canActivate: [authGuard],
    loadComponent: () => import('./features/tasks/task-list/task-list').then((m) => m.TaskList)
  },
  {
    path: '**',
    component: Redirect,
    canActivate: [homeRedirectGuard]
  }
];
