import Ajv from 'ajv/dist/2020.js';
import formats from 'ajv-formats';
import { contract, operations } from '../routes.mjs';
export const uuid = () => crypto.randomUUID();
const ajv = new Ajv({
  strict: false,
  formats: { password: true, binary: true },
});
formats(ajv);
ajv.addSchema({ $id: 'urn:estudy:api', components: contract.components });
const check = schema => ajv.compile({ $ref: 'urn:estudy:api' + schema.$ref });
export const schema = name => check({ $ref: '#/components/schemas/' + name });
const content = part => Object.values(part?.content ?? {})[0];
export const example = (id, name = 'firstLesson', status = 200) => {
  const op = operations.find(o => o['x-id'] === id);
  return structuredClone(
    content(status ? op.responses[status] : op.requestBody).examples[name].value
  );
};
export function fail(status, code, extra = {}) {
  throw Object.assign(new Error(code), {
    problem: {
      status,
      code,
      title: code,
      traceId: uuid(),
      errors: {},
      ...extra,
    },
  });
}
export const missing = () => fail(404, 'content.not_found');
export const deny = () => fail(403, 'platform.forbidden');
export const invalid = () => fail(409, 'resource.invalid_state');
export function requireStamp(record, stamp, deleted = false) {
  if (!record) missing();
  if (record.stamp !== stamp) fail(deleted ? 412 : 409, 'resource.changed');
}
export function update(record, data) {
  Object.assign(record, data, { stamp: uuid() });
  return record;
}
export const pick = (obj, names) =>
  Object.fromEntries(names.split(' ').map(k => [k, obj[k]]));
export const definitions = operations.map(op => {
  const params = (op.parameters ?? [])
    .map(p =>
      p.$ref ? contract.components.parameters[p.$ref.split('/').pop()] : p
    )
    .map(p => ({
      ...p,
      validate: p.schema.$ref ? check(p.schema) : ajv.compile(p.schema),
    }));
  return {
    ...op,
    id: op['x-id'],
    match: new RegExp(
      '^' + op.path.replace(/\{(\w+)\}/g, '(?<$1>[^/]+)') + '$'
    ),
    params,
    body: op.requestBody && check(content(op.requestBody).schema),
  };
});
export function validate(op, status, body) {
  const expected = op.responses[status];
  if (!expected) throw Error(op.operationId + ' unexpected status ' + status);
  const json = expected.content?.['application/json'];
  if (json) {
    const valid = check(json.schema);
    if (!valid(body))
      throw Error(op.operationId + ' ' + ajv.errorsText(valid.errors));
  } else if (body !== undefined)
    throw Error(op.operationId + ' unexpected body');
}
export const now = () => new Date().toISOString();
export const date = example('P05').studyDate;
export function nextDay(d, days = 1) {
  return new Date(Date.parse(d) + days * 86400000).toISOString().slice(0, 10);
}
