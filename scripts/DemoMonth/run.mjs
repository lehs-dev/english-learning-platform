import { spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const {
  MSSQL_SA_PASSWORD: password,
  MSSQL_PORT: port = '1433',
  ESTUDY_MONTH_DB: db = 'EStudyMonth',
} = process.env;
if (!password || !/^\d+$/.test(port) || !/^EStudyMonth\d{0,8}$/.test(db))
  throw Error(
    'Use node --env-file=.env scripts/DemoMonth/run.mjs seed [file.xlsx]'
  );
process.env.ConnectionStrings__PlatformDb =
  'Server=127.0.0.1,' +
  port +
  ';Database=' +
  db +
  ';User Id=sa;Password="' +
  password.replaceAll('"', '""') +
  '";Encrypt=True;TrustServerCertificate=True';
delete process.env.MSSQL_SA_PASSWORD;
function run(command, args, input) {
  const p = spawnSync(command, args, {
    stdio: [input ? 'pipe' : 'inherit', 'inherit', 'inherit'],
    input,
  });
  if (p.status !== 0) process.exit(p.status ?? 1);
}
const [action, file] = process.argv.slice(2);
if (['seed', 'extend', 'verify'].includes(action)) {
  if (file && !existsSync(file)) throw Error('Missing workbook');
  const sql =
    action === 'seed'
      ? spawnSync(process.execPath, ['client/scripts/demo-reference.mjs'])
      : undefined;
  if (sql && sql.status !== 0)
    throw Error('Cannot prepare reference dictionary');
  run(
    'dotnet',
    [
      'scripts/DemoMonth/bin/Release/net10.0/DemoMonth.dll',
      action,
      ...(file ? [file] : []),
    ],
    sql?.stdout
  );
} else if (action === 'start') {
  run('docker', ['compose', 'up', '-d', '--wait', 'sqlserver', 'mailpit']);
  process.env.VITE_DEMO_MAIL = 'true';
  Object.assign(process.env, {
    Email__Host: '127.0.0.1',
    Email__Port: process.env.DEMO_SMTP_PORT || '1025',
    Email__From: 'estudy@example.test',
    Email__EnableSsl: 'false',
  });
  run('npm', ['--prefix', 'client', 'run', 'dev:google']);
} else throw Error('Expected seed [file.xlsx], extend, verify or start');
