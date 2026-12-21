import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'customers',
    title: 'Customers',
    loadComponent: () =>
      import('./customers/customer-list/customer-list').then((m) => m.CustomerList),
  },
];
