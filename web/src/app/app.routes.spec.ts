import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { NEVER } from 'rxjs';
import { routes } from './app.routes';
import { CustomerApi } from './customers/customer-api';
import { CustomerList } from './customers/customer-list/customer-list';

describe('routes', () => {
  it('should show the customers page at /customers', async () => {
    // Arrange
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), { provide: CustomerApi, useValue: { list: () => NEVER } }],
    });
    const harness = await RouterTestingHarness.create();

    // Act
    const page = await harness.navigateByUrl('/customers', CustomerList);

    // Assert
    expect(page).toBeInstanceOf(CustomerList);
  });
});
