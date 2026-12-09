# Optivem Testing

[![Java Commit Stage](https://github.com/optivem/optivem-testing/actions/workflows/java-commit-stage.yml/badge.svg?event=push)](https://github.com/optivem/optivem-testing/actions/workflows/java-commit-stage.yml)
[![.NET Commit Stage](https://github.com/optivem/optivem-testing/actions/workflows/dotnet-commit-stage.yml/badge.svg?event=push)](https://github.com/optivem/optivem-testing/actions/workflows/dotnet-commit-stage.yml)
[![TypeScript Commit Stage](https://github.com/optivem/optivem-testing/actions/workflows/typescript-commit-stage.yml/badge.svg?event=push)](https://github.com/optivem/optivem-testing/actions/workflows/typescript-commit-stage.yml)

[![Acceptance Stage](https://github.com/optivem/optivem-testing/actions/workflows/acceptance-stage.yml/badge.svg?event=schedule)](https://github.com/optivem/optivem-testing/actions/workflows/acceptance-stage.yml)

[![Maven Central](https://img.shields.io/maven-central/v/com.optivem/optivem-testing)](https://central.sonatype.com/artifact/com.optivem/optivem-testing)
[![NuGet](https://img.shields.io/nuget/v/Optivem.Testing)](https://www.nuget.org/packages/Optivem.Testing)
[![npm](https://img.shields.io/npm/v/@optivem/optivem-testing)](https://www.npmjs.com/package/@optivem/optivem-testing)

Testing framework for multi-channel test execution across Java, .NET, and TypeScript.

Provides annotations and extensions for running the same tests across multiple channels (e.g., API, UI) with support for channel-specific filtering, data-driven testing, and test isolation.

## Structure

- `java/` — Java library published to Maven Central (`com.optivem:optivem-testing`)
- `dotnet/` — .NET library published to NuGet (`Optivem.Testing`)
- `typescript/` — TypeScript library published to npm (`@optivem/optivem-testing`)

## Releasing

To release, run the **One Click Release** workflow (`one-click-release.yml`). It bumps the version, runs the commit and acceptance stages, then calls `release-stage.yml`, which publishes the Java, .NET and TypeScript packages.

## License

MIT
