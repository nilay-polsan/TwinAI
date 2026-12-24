import '@testing-library/jest-dom/vitest';

// Spec 0063: the Borçlanma form is remembered in sessionStorage; every test starts with an empty one so nothing leaks between tests.
beforeEach(() => {
  sessionStorage.clear();
});
