import { describe, expect, it } from 'vitest'
import { makeToken } from '../test/authState'
import { isOperator, rolesFromAccessToken } from './roles'

describe('rolesFromAccessToken', () => {
  it('reads realm roles from the token payload', () => {
    expect(rolesFromAccessToken(makeToken(['operator', 'offline_access']))).toEqual(['operator', 'offline_access'])
  })

  it.each([undefined, '', 'not-a-token', 'a.b.c', `x.${btoa('{"realm_access":{"roles":"operator"}}')}.y`])(
    'returns no roles for %s',
    (token) => {
      expect(rolesFromAccessToken(token)).toEqual([])
    },
  )

  it('recognises operators only by the operator role', () => {
    expect(isOperator(makeToken(['operator']))).toBe(true)
    expect(isOperator(makeToken(['offline_access']))).toBe(false)
    expect(isOperator(undefined)).toBe(false)
  })
})
