# contracts

`openapi/villora-v1.json` is generated from the API at build time (`dotnet build services/api/Villora.slnx`)
and committed. It is the reviewed contract: CI regenerates it and fails if the committed file differs,
then diffs it against the base branch for breaking changes (oasdiff).

Do not edit it by hand. Change the endpoint code and rebuild.

The TypeScript client types are generated from this file into `packages/api-client/src/generated/`
(gitignored) with `pnpm gen:api-client`.
