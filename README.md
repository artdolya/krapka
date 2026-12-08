# krapka
Developer Tools

## .NET prereleases

The build and versioning workflows pin `artdolya/actions` to `1.1-PR001-02` for branch testing. The Actions repository cleans up PR tags on merge. Update these pins to the corresponding stable Actions tag when it becomes available.

Open a pull request from a branch in this repository to `master`. After its head passes the build and tests, the PR tagging workflow tags that commit. For example, `0.0.40-PR007-12` identifies PR 7, build run 12, based on the stable version `0.0.40`. A rerun for the same head reuses its tag.

To publish that build, open **Actions → Release Krapka → Run workflow**. Select `master` and enter the existing PR tag under `pr_tag`. The workflow packs the tagged source and attaches the NuGet packages and symbols to a GitHub prerelease. The `.nupkg` assets can be downloaded into a local NuGet source for testing. [Release workflow](.github/workflows/release.yml)

Stable versions keep their existing release flow. Publishing a full GitHub release for a numeric tag on `master` triggers the NuGet.org publication.
