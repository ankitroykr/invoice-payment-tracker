import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { Page } from '../shared/page';
import { Customer } from './customer';
import { CustomerApi } from './customer-api';

describe('CustomerApi', () => {
  let service: CustomerApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerApi);
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get the first page of customers from the API', () => {
    // Arrange
    const httpTesting = TestBed.inject(HttpTestingController);
    const page: Page<Customer> = {
      items: [{ id: 1, name: 'Acme Ltd', email: 'accounts@acme.example' }],
      totalCount: 1,
      nextLink: null,
    };
    let received: Page<Customer> | undefined;

    // Act
    service.list().subscribe((value) => (received = value));

    // Assert
    const request = httpTesting.expectOne(`${environment.apiUrl}/api/customers`);
    expect(request.request.method).toBe('GET');
    request.flush(page);
    expect(received).toEqual(page);
  });
});
