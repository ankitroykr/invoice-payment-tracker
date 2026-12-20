import { TestBed } from '@angular/core/testing';
import { broadcastResponseToMainFrame } from '@azure/msal-browser/redirect-bridge';
import { Redirect } from './redirect';

vi.mock('@azure/msal-browser/redirect-bridge', () => ({
  broadcastResponseToMainFrame: vi.fn().mockResolvedValue(undefined),
}));

describe('Redirect', () => {
  it('should pass the sign-in response to MSAL', async () => {
    // Arrange
    const fixture = TestBed.createComponent(Redirect);

    // Act
    await fixture.whenStable();

    // Assert
    expect(broadcastResponseToMainFrame).toHaveBeenCalledOnce();
  });
});
