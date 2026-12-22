import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Page } from '../shared/page';
import { Customer } from './customer';

/** Calls the API's customer endpoints. */
@Service()
export class CustomerApi {
  private readonly http = inject(HttpClient);

  /** Gets the first page of customers. */
  list(): Observable<Page<Customer>> {
    return this.http.get<Page<Customer>>(`${environment.apiUrl}/api/customers`);
  }
}
