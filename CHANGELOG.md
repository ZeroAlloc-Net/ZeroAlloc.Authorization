# Changelog

## [3.0.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v3.0.3...v3.0.4) (2026-12-31)


### Bug Fixes

* deny a request whose policy requirement cannot be checked ([#254](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/254)) ([ead2f3d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/ead2f3d025334bff19595aba2db35e3527907f24))

## [3.0.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v3.0.2...v3.0.3) (2026-12-30)


### Bug Fixes

* reject a generic [Policy] class with ZAUTH010 ([#249](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/249)) ([46aa7c1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/46aa7c18a0f541d9566804edc924aee3a21fb226))

## [3.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v3.0.1...v3.0.2) (2026-12-30)


### Performance Improvements

* type generated policy locals as the policy class, gate generated deny and pending paths ([#238](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/238)) ([52decf7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/52decf74b6a6e2e3f7b0c78090fa33d5dda28920))

## [3.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v3.0.0...v3.0.1) (2026-11-22)


### Bug Fixes

* build the generator against Roslyn 5.0 so every .NET 10 SDK loads it ([#218](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/218)) ([6b3616c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/6b3616c203f385ff694ef43d95fb2ea62eeb8b35))

## [3.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.3.1...v3.0.0) (2026-11-21)


### ⚠ BREAKING CHANGES

* net8.0 and net9.0 assets are no longer shipped; move to net10.0 or net11.0, or stay on 2.x. See the migration notes in the release.

### Features

* target net10.0 and net11.0, drop net8.0 and net9.0 ([54f910a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/54f910a9b199785ea0e7128574cbea05eca0e364))

## [2.3.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.3.0...v2.3.1) (2026-11-16)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([#207](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/207)) ([3d535f7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/3d535f77a6b1e6fc1fed2b3cb5c64f715a86abc2))

## [2.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.2.2...v2.3.0) (2026-11-11)


### Features

* add net11.0 target ([#191](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/191)) ([84da801](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/84da801347cf233a9919051f6567738d265284b0))


### Documentation

* add context7.json to claim the library on Context7 ([#193](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/193)) ([1045638](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/104563897138aad298c2bd8dc4d63f2531dd1779))

## [2.2.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.2.1...v2.2.2) (2026-11-06)


### Bug Fixes

* keep the registration internal when a project declares no policies itself ([#185](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/185)) ([84557af](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/84557af725d65679e7a5812e0e6b650cb5a10fbb)), closes [#181](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/181)

## [2.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.2.0...v2.2.1) (2026-10-29)


### Bug Fixes

* skip inaccessible types from referenced assemblies in the generator ([#179](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/179)) ([7c1ff97](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/7c1ff97cee4b3646c55f0b55d2b14f4c6ae9b2cf))

## [2.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.9...v2.2.0) (2026-10-29)


### Features

* **generator:** let a project make the generated registration internal ([#176](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/176)) ([cc5d8d8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/cc5d8d810e95cb5a697da935ee1f18b14e451003))

## [2.1.9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.8...v2.1.9) (2026-10-28)


### Bug Fixes

* always emit AddZeroAllocAuthorization and register a probe marker ([#171](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/171)) ([7d3ee51](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/7d3ee51f8dab89d1f721014e36bc84cadcc4a6e0)), closes [#170](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/170)
* bind hosts to the policy layer in a layered app, not an empty AddZeroAllocAuthorization ([#174](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/174)) ([79399d6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/79399d601ab2352aebcf6c3c8db03870a5b68974))

## [2.1.8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.7...v2.1.8) (2026-10-18)


### Documentation

* re-run the benchmarks pinned, with three launches ([#160](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/160)) ([d6949fd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/d6949fd130b4f3039ad20538d44e94d1daa950f6))

## [2.1.7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.6...v2.1.7) (2026-10-16)


### Documentation

* rewrite the readme as a product page ([#146](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/146)) ([3e19bee](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/3e19bee071046a7404cf07a9b98d5447bb29c98a))

## [2.1.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.5...v2.1.6) (2026-10-15)


### Documentation

* correct readme types, diagnostics and allocation claim ([#142](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/142)) ([351c575](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/351c575ff8aeb6b941375d612727c58c88217c46))

## [2.1.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.4...v2.1.5) (2026-09-30)


### Bug Fixes

* a null argument or name array no longer crashes the generator ([f1aa134](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/f1aa1344d9f68642de7af15fb83db7222c6e9848))
* a policy required twice no longer declares the same local twice ([f1aa134](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/f1aa1344d9f68642de7af15fb83db7222c6e9848))
* generated dispatch passes float, negative enum, escaped string and char, typeof and array arguments correctly ([f1aa134](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/f1aa1344d9f68642de7af15fb83db7222c6e9848))

## [2.1.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.3...v2.1.4) (2026-09-28)


### Bug Fixes

* mark released analyzer rules and public api as shipped and automate the move ([#126](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/126)) ([11942ba](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/11942ba130b45e37cbad1e511e0b7e5483a9c00b))
* report ZAUTH diagnostics at the class or attribute they are about ([#129](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/129)) ([c2e40ac](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/c2e40acd0de18f35ae7e445664c8a0ec62a48727))

## [2.1.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.2...v2.1.3) (2026-09-20)


### Bug Fixes

* **ci:** pin the SDK floor at the .NET 10 GA band, not the newest patch ([#110](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/110)) ([db72964](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/db72964d69b2ae9026c20a335136a7c185c37cd6))

## [2.1.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.1...v2.1.2) (2026-09-20)


### Bug Fixes

* stop the pack smoke test overwriting the build output ([#108](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/108)) ([563fdb6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/563fdb6d25c9d93384e8a3c43d3424f38d4bb951))

## [2.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.1.0...v2.1.1) (2026-09-20)


### Bug Fixes

* declare current sibling package versions ([#106](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/106)) ([bce3555](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/bce355523da1867ff6f37ae020b487baac82385b))

## [2.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.0.2...v2.1.0) (2026-05-23)


### Features

* v2.1 — OR composition + parameterized policies + resource-based authz ([#1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/1)+[#2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/2)+[#3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/3)) ([#28](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/28)) ([4aa90bc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/4aa90bc403e2b842eca872aa597fb73d62e1a503))


### Bug Fixes

* **generator:** discovery walkers now process nested types ([#29](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/29)) ([c0dd1ee](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/c0dd1eec64ca923f95b159cf7c36ce64d8c4b4f8))

## [2.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.0.1...v2.0.2) (2026-05-22)


### Bug Fixes

* fire analyzer-filter guards before _HandlePackageFileConflicts (2.0.2) ([#24](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/24)) ([d7e30a6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/d7e30a6a48b732f48a1393cc91854e5c07e46316))

## [2.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v2.0.0...v2.0.1) (2026-05-22)


### Features

* split ZeroAlloc.Authorization.Generator into a standalone package (2.0.1) ([#22](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/22)) ([9333bdc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/9333bdc609ca68417aaf1b8366f414a6e09b8611))

## [2.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.2.2...v2.0.0) (2026-05-19)


### ⚠ BREAKING CHANGES

* drop sync IsAuthorized, async IsAuthorizedAsync, sync Evaluate from IAuthorizationPolicy. All policies must now implement async EvaluateAsync only. Sync-completing policies wrap their result in new ValueTask<...>(result) — allocation-free.

### Features

* v2 — source-generated policy registry + [Policy]/[RequirePolicy] rename ([#19](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/19)) ([5e3b2c7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/5e3b2c71412b897145c2fc82283b32dd3cefd93b))


### Documentation

* v2 - rename to [Policy]/[RequirePolicy], async-only IAuthorizationPolicy ([#21](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/21)) ([9263ec5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/9263ec55c36dbc380ab65099e2e9a1afd183c4fc))

## [1.2.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.2.1...v1.2.2) (2026-05-12)


### Bug Fixes

* **readme:** absolute GitHub URLs so nuget.org links resolve ([#17](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/17)) ([9dfcab4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/9dfcab43c0c1d8afe9cd052d7898912d81ab416e))

## [1.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.2.0...v1.2.1) (2026-05-07)


### Documentation

* **backlog:** add host-coupling notes for items affecting Mediator.Authorization ([#13](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/13)) ([cddf38c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/cddf38cef1f4d3be19187fb3f60309b75bf020ed))
* **backlog:** mark item [#6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/6) (Certify the ZeroAlloc promise) as DONE ([#16](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/16)) ([3fd239e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/3fd239e7f7c11897feca52173c3d4ec5f262137f))

## [1.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.1.1...v1.2.0) (2026-05-06)


### Features

* **certify:** AOT-enforced allocation gate for happy-path APIs ([#11](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/11)) ([3cfad38](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/3cfad383a4c1c230ecd5beebcd96679987078991))

## [1.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.1.0...v1.1.1) (2026-05-03)


### Bug Fixes

* **release-please:** drop pre-major flags + rename changelog-types→changelog-sections ([#7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/issues/7)) ([dce002f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/dce002f5a6c6d4b7756e619c5b45428513327f68))

## [1.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/compare/v1.0.0...v1.1.0) (2026-05-01)


### Features

* add [Authorize] and [AuthorizationPolicy] attributes ([adb2ae6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/adb2ae6c778b71409178df4078b8f605c59c1faf))
* add AuthorizationFailure struct for structured deny info ([f92e6d0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/f92e6d0536f2aff7ecdc29b862fef5dcf56e21d3))
* add Evaluate/EvaluateAsync via UnitResult&lt;AuthorizationFailure&gt; ([ffb1901](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/ffb19018f5178b1a323a48527372e5285200ea3a))
* add IAuthorizationPolicy with async overload via default-interface-method ([ea51654](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/ea51654da3320675f4e9f6b1cde4474f99d7edd0))
* add ISecurityContext + AnonymousSecurityContext ([f6a5dd7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/f6a5dd7e57487fb0923f50953150847bdb435210))
* add PolicyEvaluationBenchmarks (BenchmarkDotNet harness) ([715ffc3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/715ffc3bbb56e5ea219949031749b51361542794))
* aot smoke test exercises every public path ([3fe4143](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/3fe414348d65e8e837804997ae04cb10ba6572e1))
* ZeroAlloc.Authorization 1.0 readiness ([6583f9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/6583f9d8153807e966d77e5b0ebfff9cd290f7b7))


### Bug Fixes

* guard AuthorizationFailure.Code against default-struct null ([ab4bae2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/ab4bae244d8452487a8aec6802dd4250a5ae1b61))
* harden public API contracts (null-checks, attribute targets, cancellation) ([968c82c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Authorization/commit/968c82c3a43a3835ee02303b77dfcb34ed9ce1b1))

## Changelog

All notable changes to ZeroAlloc.Authorization will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
