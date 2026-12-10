# Reproducible release build inputs

This record is the source of truth for external inputs used to build a release
artifact. Every image digest and GitHub Action revision is immutable; Renovate
is responsible for proposing reviewed updates.

| Input | Pinned revision | Used by |
| --- | --- | --- |
| Terraform CLI | `1.14.2`, `hashicorp/terraform@sha256:eee2f7d5725bfcfd734dfc9fe5a3df4b58b00eb8cc874993458108d8943265cf` | Local, Azure, and S3-compatible Terraform smoke tests |
| Terraform CLI support window | `1.12.0`, `hashicorp/terraform@sha256:be40b1de9a0f97b1e859235aca824d1bac4cf5c0dd715074aa45595ea055aa8b`; `1.14.2`, `hashicorp/terraform@sha256:eee2f7d5725bfcfd734dfc9fe5a3df4b58b00eb8cc874993458108d8943265cf` | Release certification matrix for Local, Azurite, MinIO, signed-provider, and non-root image evidence |
| terraform-config-inspect | `2fb54c236733ee65ee877105d595c124c993c64d` archive SHA-256 `83aedf832593023babc90bd49dce5adb58e8f0774bacea4992a3d350f33af915`, rebuilt with `golang.org/x/text@v0.41.0` | Release Docker image |
| Go builder | `golang:1.27-alpine@sha256:cf2fc05a29c7c40e7e14c6528ed5ca016d2b82daa1104c8004d9679589c7ed4d` | terraform-config-inspect build stage |
| Node builder | `node:24-alpine@sha256:0b019592717d952c939500c73f855a8441f7b6d0b9ad4b4cdcaf086c7de477c4` | Generated frontend build stage |
| .NET SDK builder | `mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e` | Release Docker image |
| terraform-provider-smoke build inputs | Digest-pinned `.NET SDK` above; Alpine v3.24 release series `bash~5.3`, `gnupg~2.4`, `openssl~3.5`, `python3~3.14` | Non-root fabricated-provider certification helper. Pinned to upstream series, not exact revisions, because Alpine deletes superseded revisions from its mirrors and exact pins broke the build on every Alpine patch. Changing a series requires updating this row and its Dockerfile together. |
| ASP.NET runtime | `mcr.microsoft.com/dotnet/aspnet:10.0-alpine@sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a`; Alpine floors `busybox>=1.37.0-r32`, `busybox-binsh>=1.37.0-r32`, `ssl_client>=1.37.0-r32` | Release Docker image. OS patches normally arrive with base-image digest refreshes, which skip the release-age soak. Floors (`>=`) cover only the gap before Microsoft rebuilds; they never go stale the way exact revision pins did, and become no-ops once the base catches up. |
| Development .NET SDK | `mcr.microsoft.com/dotnet/sdk:10.0@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd` | Development Docker image |
| PostgreSQL | `postgres:18@sha256:64c8b0d31e4ab6ea665e8426ea406a94bf52de3c05b3a4a8bf713704eefa9328` | Development Compose stack and storage-emulator smoke tests |
| pgAdmin | `dpage/pgadmin4:latest@sha256:be5b963a2c81bef2aef121e88d0258842b9594f096d83eb95ab6b11f071e1077` | Development Compose stack |
| Azurite | `mcr.microsoft.com/azure-storage/azurite:3.33.0@sha256:2628ee10a72833cc344b9d194cd8b245543892b307d16cf26a2cf55a15b816af` | Azure Blob storage-emulator smoke tests |
| MinIO server | `pgsty/minio:RELEASE.2026-08-04T00-00-00Z@sha256:b6bfe7239bfc83fb90d31612d9704d86039dd714f7904b3f1ad68f211e602372` | S3-compatible storage-emulator smoke tests |
| MinIO client | `pgsty/mc:RELEASE.2026-10-18T00-00-00Z@sha256:6ecdaec70bc5e8cf9d0e9a70c190f3beb1c83f11617ff4333f1fcd71ab1daf18` | S3-compatible storage-emulator initialization |
| Caddy | `caddy:2.11-alpine@sha256:003a97808e781aa9f7e75cc2f43d34d461099031faf5e20faefb9f61126836f0` | Storage-emulator smoke-test reverse proxy |

The gate at `scripts/verification/gates/supply-chain-pinning.sh` ensures these
references remain immutable, including every Compose image used by development
or the CI storage-emulator smoke tests, and that all workflow actions use a
40-character commit SHA. It deliberately permits a human-readable version
comment beside an action SHA, but never a mutable action tag as the executable
reference.
