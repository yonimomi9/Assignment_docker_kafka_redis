import { User } from './auth.models';
import { isAdmin } from './roles';

const person = (roles: string[]): User => ({ id: 1, username: 'u', firstName: 'A', lastName: 'B', email: 'a@b.c', roles });

describe('isAdmin', () => {
  it('is true for an Admin', () => {
    expect(isAdmin(person(['Admin']))).toBe(true);
  });

  it('is true when Admin is one of several roles', () => {
    expect(isAdmin(person(['Operator', 'Admin']))).toBe(true);
  });

  it('is false for an Operator', () => {
    expect(isAdmin(person(['Operator']))).toBe(false);
  });

  it('is false for no roles, no user or undefined', () => {
    expect(isAdmin(person([]))).toBe(false);
    expect(isAdmin(null)).toBe(false);
    expect(isAdmin(undefined)).toBe(false);
  });

  it('is case sensitive, like the API role names', () => {
    expect(isAdmin(person(['admin']))).toBe(false);
  });
});
