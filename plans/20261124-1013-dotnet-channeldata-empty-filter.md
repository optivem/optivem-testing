# .NET `ChannelData` must not widen an empty `CHANNEL` filter (2026-11-24 10:13 UTC)

## TL;DR

**Why:** In `dotnet/Optivem.Testing/ChannelDataAttribute.cs` (`GetData`, the `CHANNEL` filter block), a filter that matches none of the attribute's channels falls back to *all* of them (`if (filtered.Length > 0) channelsToUse = filtered;`). So a UI-only test (`[ChannelData(ChannelType.UI)]`) also runs in shop's `CHANNEL=API` suites. That doubles the browser load and caused shop's isolated-API "order had no shipping address" failures. Java and TypeScript already get this right: Java's `ChannelExtension` returns one disabled invocation ("`<X> channel was not specified`"), and TS `channel.ts` registers zero tests.

**End result:** With `CHANNEL` set, .NET runs only the matching channels. A test with no matching channel is reported as **skipped** with the same message as Java, and it never runs on another channel. Released as Optivem.Testing 1.1.10, and shop moved to it.

## Steps

1. **Red test first** in `dotnet/Optivem.Testing.Tests/ChannelDataAttributeTests.cs`: with `CHANNEL=API`, call `GetData` on a `[ChannelData(ChannelType.UI)]` method and assert that no row has channel `UI`. Cover all four modes: simple, `ChannelInlineData`, `ChannelClassData` and `ChannelMemberData`. Also cover `AlsoForFirstRow` / `ChannelInlineData.Also` when the extra channel matches the filter. That row must still run, because the `Also` loops already filter by `CHANNEL`. Restore the environment variable in a `finally` block.
2. **Fix:** set `channelsToUse = filtered` even when it is empty (delete the `Length > 0` guard).
3. **Empty result is skipped, not "No data found".** xUnit 2.9.3 fails a theory whose data is empty. **Recommended:** when the filtered base set is empty *and* no `Also`/`AlsoForFirstRow` channel matches, report the test as skipped with `"<CHANNEL> channel was not specified"`, the same message as Java. A custom `DataDiscoverer` for `ChannelDataAttribute` can do this by returning a skipped theory case. **Why:** this matches Java, and gh-optivem's `spec status` already treats that Java skip as not-applicable (shop REL #71), so the result stays consistent across languages. Fallback if the discoverer route is too heavy: return zero rows and rely on the runner's `--filter`. Reject this if the test turns red with "No data found".
4. Bump `VERSION` to 1.1.10, then release with the usual release-stage workflow.
5. In shop, bump `Optivem.Testing` from 1.1.9 to 1.1.10 in every `system-test/dotnet/**/*.csproj` (this is a separate shop unit, not this repo). Run `--sample` for monolith-dotnet. Then check that the isolated-API suite no longer lists the UI-only tests (for example `BrowseCatalogNegativeIsolatedTest`) as run.

Source: `shop/plans/20261110-1207-system-test-reliability-followups.md` #65

## ▶ Next executable step (resume here)

Step 1: add the red `CHANNEL=API` + UI-only test cases to `dotnet/Optivem.Testing.Tests/ChannelDataAttributeTests.cs` and run `dotnet test` in `dotnet/` to confirm they fail on the current fallback.
