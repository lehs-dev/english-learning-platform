import { readFileSync } from 'node:fs';
export const contract = JSON.parse(
  readFileSync(
    new URL('../../contracts/EStudy.Api.v2.json', import.meta.url),
    'utf8'
  )
);
export const operations = Object.entries(contract.paths).flatMap(
  ([path, methods]) =>
    Object.entries(methods).map(([verb, op]) => ({
      ...op,
      path,
      method: verb.toUpperCase(),
    }))
);
// Only include transport metadata in the browser bundle.
export const routes = Object.fromEntries(
  [
    ...operations,
    ...Object.entries(
      JSON.parse(
        readFileSync(
          new URL('../../contracts/EStudy.Api.v3.json', import.meta.url),
          'utf8'
        )
      ).paths
    ).flatMap(([path, methods]) =>
      Object.entries(methods).map(([verb, op]) => ({
        ...op,
        path,
        method: verb.toUpperCase(),
        v3: true,
      }))
    ),
  ].map(op => [
    op.operationId,
    {
      path: op.path,
      method: op.method,
      key: op.v3
        ? op.method !== 'GET'
        : (op.parameters?.some(p => p.$ref?.endsWith('/Key')) ?? false),
    },
  ])
);
