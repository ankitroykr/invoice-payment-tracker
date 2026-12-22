import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, Observable, of } from 'rxjs';
import { Page } from '../../shared/page';
import { Customer } from '../customer';
import { CustomerApi } from '../customer-api';

type CustomersState =
  { status: 'loading' } | { status: 'loaded'; page: Page<Customer> } | { status: 'error' };

/** Lists the customers. */
@Component({
  imports: [],
  selector: 'app-customer-list',
  styleUrl: './customer-list.css',
  templateUrl: './customer-list.html',
})
export class CustomerList {
  private readonly customerApi = inject(CustomerApi);

  protected readonly customers = toSignal(this.loadCustomers(), {
    initialValue: { status: 'loading' } as CustomersState,
  });

  // toSignal throws when read after an error, so the error becomes a state instead.
  private loadCustomers(): Observable<CustomersState> {
    return this.customerApi.list().pipe(
      map((page): CustomersState => ({ status: 'loaded', page })),
      catchError((error: unknown) => {
        console.error('Could not load customers.', error);
        return of<CustomersState>({ status: 'error' });
      }),
    );
  }
}
