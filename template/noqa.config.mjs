// The test runner for this solution: `npx no-qa-team` opens a dashboard, `npx no-qa-team run fast` runs in a terminal.
// See https://github.com/Software-First-Gr/no-qa-team
const test = (project, args = '') => `dotnet test --project tests/${project} -c Release --no-build -- ${args}`;
// $NOQA_COVERAGE_DIR is a clean folder the runner makes for suites with a coverage gate; it reads the report from there.
const withCoverage = (project, args = '') =>
  test(project, `--coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$NOQA_COVERAGE_DIR" ${args}`);

/** @type {import('no-qa-team').Config} */
export default {
  name: 'StoaApp',
  phases: [
    { id: 'build', name: 'Build' },
    { id: 'fast', name: 'Fast checks', parallel: 3 },
    { id: 'docker', name: 'With PostgreSQL (Docker)' },
  ],
  suites: [
    {
      id: 'build',
      phase: 'build',
      name: 'Build (Release)',
      desc: 'Once, in Release. Every suite below runs --no-build against it: test the build you ship.',
      run: 'dotnet build -c Release',
      needs: ['dotnet'],
      est: 25,
    },
    {
      id: 'domain',
      phase: 'fast',
      name: 'Domain',
      desc: 'The business rules, no database. Coverage gate on the Domain project.',
      run: withCoverage('Domain.UnitTests'),
      after: ['build'],
      needs: ['dotnet'],
      parser: 'dotnet-mtp',
      coverage: { package: 'StoaApp.Domain', line: 90, branch: 70 },
      est: 5,
    },
    {
      id: 'application',
      phase: 'fast',
      name: 'Application',
      desc: 'Validators, the validation behavior, mappings.',
      run: test('Application.UnitTests'),
      after: ['build'],
      needs: ['dotnet'],
      parser: 'dotnet-mtp',
      est: 5,
    },
    {
      id: 'architecture',
      phase: 'fast',
      name: 'Architecture',
      desc: 'Layers point the right way; every command has a validator; every request returns a result.',
      run: test('Architecture.Tests'),
      after: ['build'],
      needs: ['dotnet'],
      parser: 'dotnet-mtp',
      est: 5,
    },
    {
      id: 'api',
      phase: 'docker',
      name: 'API, end to end',
      desc: 'Real HTTP, real sign-in, real PostgreSQL. Coverage gate on the Application project.',
      run: withCoverage('Api.FunctionalTests', '--filter-not-trait "Category=AccessMatrix"'),
      after: ['build'],
      needs: ['dotnet', 'docker'],
      parser: 'dotnet-mtp',
      coverage: { package: 'StoaApp.Application', line: 85, branch: 70 },
      est: 20,
    },
    {
      id: 'matrix',
      phase: 'docker',
      name: 'Access matrix',
      desc: 'Every persona calls every endpoint; any difference from the spec fails, all listed at once.',
      run: test('Api.FunctionalTests', '--filter-trait "Category=AccessMatrix"'),
      after: ['build'],
      needs: ['dotnet', 'docker'],
      parser: 'dotnet-mtp',
      est: 15,
    },
  ],
  presets: {
    fast: ['domain', 'application', 'architecture'],
    complete: '*',
  },
};
