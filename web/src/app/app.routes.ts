import { Routes } from '@angular/router';
import { authGuard } from './auth/auth-guard';

export const routes: Routes = [
  {
    path: 'customers',
    title: 'Customers',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./customers/customer-list/customer-list').then((m) => m.CustomerList),
  },
];
