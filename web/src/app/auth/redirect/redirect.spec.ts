import { TestBed } from '@angular/core/testing';
import { broadcastResponseToMainFrame } from '@azure/msal-browser/redirect-bridge';
import { Redirect } from './redirect';

vi.mock('@azure/msal-browser/redirect-bridge', () => ({
  broadcastResponseToMainFrame: vi.fn().mockResolvedValue(undefined),
}));

describe('Redirect', () => {
  beforeEach(() => {
    vi.mocked(broadcastResponseToMainFrame).mockClear();
  });

  it('should pass the sign-in response to MSAL', async () => {
    // Arrange
    const fixture = TestBed.createComponent(Redirect);

    // Act
    await fixture.whenStable();

    // Assert
    expect(broadcastResponseToMainFrame).toHaveBeenCalledOnce();
  });

  it('should show a link home when there is no sign-in to finish', async () => {
    // Arrange
    const failure = new Error('empty_response');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    vi.mocked(broadcastResponseToMainFrame).mockRejectedValueOnce(failure);
    const fixture = TestBed.createComponent(Redirect);
    const compiled = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    await vi.waitFor(() => expect(compiled.textContent).toContain("We couldn't sign you in."));
    expect(compiled.textContent).not.toContain('Signing you in...');
    expect(compiled.querySelector('a')?.getAttribute('href')).toBe('/');
    expect(consoleError).toHaveBeenCalledWith('Could not finish signing in.', failure);
    consoleError.mockRestore();
  });
});
