import { createHash } from 'node:crypto';
import { readFile, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import openapiTS, { astToString } from 'openapi-typescript';
import { format, resolveConfig } from 'prettier';

const contracts = new URL('../../contracts/', import.meta.url);
const output = new URL(
  '../src/shared/api/generated/schema-v2.d.ts',
  import.meta.url
);
const schema = JSON.parse(
  await readFile(new URL('EStudy.Api.v2.json', contracts), 'utf8')
);
const rules = await readFile(new URL('EStudy.Api.v2.md', contracts), 'utf8');
const fingerprint = createHash('sha256')
  .update(JSON.stringify(schema))
  .update('\n')
  .update(rules.replaceAll('\r\n', '\n'))
  .digest('hex');

// Intentional revisions require both API owners to review the new baseline.
if (
  fingerprint !==
  '4cc10e5f49f169db194d342be864cd636ea9b6a4898351b2ae0dc7361787cbd7'
) {
  throw new Error(
    'Frozen v2 contract changed. Review both sides before updating the pin. SHA-256: ' +
      fingerprint
  );
}
const declarations = await openapiTS(schema, {
  alphabetize: true,
  defaultNonNullable: false,
});
const filepath = fileURLToPath(output);
const contents = await format(
  '// Generated from contracts/EStudy.Api.v2.json. Run npm run contracts:v2:generate.\n' +
    '// Frozen contract. Do not edit generated types.\n' +
    astToString(declarations),
  { ...(await resolveConfig(filepath)), filepath }
);
if (process.argv.includes('--check')) {
  const previous = await readFile(output, 'utf8');
  if (previous.replaceAll('\r\n', '\n') !== contents) {
    throw new Error(
      'Stale v2 declarations. Run npm run contracts:v2:generate.'
    );
  }
  console.log('Frozen v2 contract and generated declarations match.');
} else {
  await writeFile(output, contents);
  console.log('Generated src/shared/api/generated/schema-v2.d.ts.');
}
