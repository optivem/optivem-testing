# optivem-testing — Claude Code conventions

Test libraries for .NET (`dotnet/`), Java (`java/`) and TypeScript (`typescript/`), which the other repos build on. Versioning and releases: `CONTRIBUTING.md`.

## Verification gate

What a change must pass before its commit: the build and tests of each language it touches, the same as that language's commit stage in CI (`.github/workflows/<language>-commit-stage.yml`):

- .NET (`dotnet/`): `dotnet restore && dotnet build --no-restore --configuration Release && dotnet test --no-build --configuration Release`.
- Java (`java/`): `./gradlew core:build --no-daemon`.
- TypeScript (`typescript/`): `npm ci && npm run build && npm test`.

A change to the public API of one language keeps the three libraries in step (the same feature in each), or says why not. A toolchain missing locally leaves that language's check to CI, named as not run locally, never counted as passed.
