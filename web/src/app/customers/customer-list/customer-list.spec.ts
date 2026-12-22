import { TestBed } from '@angular/core/testing';
import { NEVER, Observable, of, throwError } from 'rxjs';
import { Page } from '../../shared/page';
import { Customer } from '../customer';
import { CustomerApi } from '../customer-api';
import { CustomerList } from './customer-list';

describe('CustomerList', () => {
  const list = vi.fn<() => Observable<Page<Customer>>>();

  beforeEach(async () => {
    list.mockReset();
    list.mockReturnValue(of({ items: [], totalCount: 0, nextLink: null }));
    await TestBed.configureTestingModule({
      imports: [CustomerList],
      providers: [{ provide: CustomerApi, useValue: { list } }],
    }).compileComponents();
  });

  it('should create', () => {
    // Arrange
    const fixture = TestBed.createComponent(CustomerList);

    // Act
    const component = fixture.componentInstance;

    // Assert
    expect(component).toBeTruthy();
  });

  it('should show each customer in a table', async () => {
    // Arrange
    list.mockReturnValue(
      of({
        items: [
          { id: 1, name: 'Acme Ltd', email: 'accounts@acme.example' },
          { id: 2, name: 'Globex plc', email: 'billing@globex.example' },
        ],
        totalCount: 2,
        nextLink: null,
      }),
    );
    const fixture = TestBed.createComponent(CustomerList);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    const rows = [...compiled.querySelectorAll('tbody tr')].map((row) =>
      [...row.querySelectorAll('td')].map((cell) => cell.textContent?.trim()),
    );
    expect(rows).toEqual([
      ['Acme Ltd', 'accounts@acme.example'],
      ['Globex plc', 'billing@globex.example'],
    ]);
  });

  it('should show a loading message while the customers load', async () => {
    // Arrange
    list.mockReturnValue(NEVER);
    const fixture = TestBed.createComponent(CustomerList);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(compiled.textContent).toContain('Loading customers...');
    expect(compiled.querySelector('table')).toBeNull();
  });

  it('should show an error message when the customers fail to load', async () => {
    // Arrange
    const failure = new Error('Network down');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    list.mockReturnValue(throwError(() => failure));
    const fixture = TestBed.createComponent(CustomerList);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(compiled.querySelector('[role="alert"]')?.textContent).toContain(
      "We couldn't load the customers.",
    );
    expect(compiled.querySelector('table')).toBeNull();
    expect(consoleError).toHaveBeenCalledWith('Could not load customers.', failure);
    consoleError.mockRestore();
  });
});
