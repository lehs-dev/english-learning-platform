// These roots are executable entry points, not exclusions from reachability.
export const frontendGraph = {
  sourceDirectory: 'src',
  applicationEntries: ['index.html'],
  toolingEntries: [
    {
      path: 'tests/study-session.test.mjs',
      reason: 'Practice selection, question order and write retries.',
    },
    {
      path: 'tests/account-filters.test.mjs',
      reason: 'Account state, role and date filters.',
    },
    {
      path: 'tests/video-playback.html',
      reason: 'Browser video contract fixture.',
    },
    {
      path: 'tests/activity-payload.test.mjs',
      reason: 'JSON payload boundary tests.',
    },
    {
      path: 'tests/csrf-token.test.mjs',
      reason: 'CSRF response boundary tests.',
    },
    {
      path: 'tests/saved-video-links.test.mjs',
      reason: 'Saved video preference tests.',
    },
    {
      path: 'tests/module-graph.test.mjs',
      reason: 'Architecture gate violation fixtures.',
    },
    {
      path: 'vite.config.ts',
      reason: 'Vite development and build configuration.',
    },
    {
      path: 'scripts/generate-contracts.mjs',
      reason: 'OpenAPI contract generator.',
    },
    {
      path: 'scripts/check-module-graph.mjs',
      reason: 'Frontend architecture gate.',
    },
    {
      path: '../scripts/export-study-catalog.mjs',
      reason: 'Backend seed catalog exporter.',
    },
  ],
  sourceLoaders: [
    { module: 'tests/loadTypeScript.mjs', export: 'loadTypeScript' },
  ],
  // A source module used only by tooling needs an exact path and a reason here.
  toolingOnlySources: {},
};
