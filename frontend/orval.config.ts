import { defineConfig } from 'orval';

export default defineConfig({
  api: {
    input: {
      target: '../docs/api/openapi.yaml',
    },
    output: {
      mode: 'tags-split',
      target: 'src/shared/api/generated',
      schemas: 'src/shared/api/generated/model',
      client: 'react-query',
      httpClient: 'fetch',
      clean: true,
      formatter: 'prettier',
      mock: {
        path: 'src/shared/api/mocks/generated',
        indexMockFiles: true,
        generators: [
          { type: 'msw', useExamples: true },
          { type: 'faker', useExamples: true },
        ],
      },
      override: {
        mutator: {
          path: './src/shared/api/http.ts',
          name: 'httpClient',
        },
        fetch: {
          includeHttpResponseReturnType: false,
        },
      },
    },
  },
});
