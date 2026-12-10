FROM golang:1.27-alpine@sha256:cf2fc05a29c7c40e7e14c6528ed5ca016d2b82daa1104c8004d9679589c7ed4d AS terraform-config-inspect
ARG TERRAFORM_CONFIG_INSPECT_VERSION=2fb54c236733ee65ee877105d595c124c993c64d
ARG TERRAFORM_CONFIG_INSPECT_ARCHIVE_SHA256=83aedf832593023babc90bd49dce5adb58e8f0774bacea4992a3d350f33af915
ARG TERRAFORM_CONFIG_INSPECT_X_TEXT_VERSION=0.41.0
RUN mkdir /src \
    && wget -qO /tmp/terraform-config-inspect.tar.gz \
        "https://github.com/hashicorp/terraform-config-inspect/archive/${TERRAFORM_CONFIG_INSPECT_VERSION}.tar.gz" \
    && echo "${TERRAFORM_CONFIG_INSPECT_ARCHIVE_SHA256}  /tmp/terraform-config-inspect.tar.gz" | sha256sum -c - \
    && tar -xzf /tmp/terraform-config-inspect.tar.gz --strip-components=1 -C /src \
    && cd /src \
    && go get "golang.org/x/text@v${TERRAFORM_CONFIG_INSPECT_X_TEXT_VERSION}" \
    && GOBIN=/out go install .

FROM node:24-alpine@sha256:0b019592717d952c939500c73f855a8441f7b6d0b9ad4b4cdcaf086c7de477c4 AS frontend
WORKDIR /app/TerraformRegistry/web-src
COPY TerraformRegistry/web-src/package.json TerraformRegistry/web-src/package-lock.json ./
RUN npm ci
COPY TerraformRegistry/web-src/ ./
ARG FRONTEND_BUILD_MARKER=local
RUN printf '%s\n' "$FRONTEND_BUILD_MARKER" > public/.build-marker && npm run generate

FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e AS build
WORKDIR /app


# Copy solution and project files
COPY terraform-registry.sln ./
COPY TerraformRegistry/TerraformRegistry.csproj TerraformRegistry/
COPY TerraformRegistry.API/TerraformRegistry.API.csproj TerraformRegistry.API/
COPY TerraformRegistry.AzureBlob/TerraformRegistry.AzureBlob.csproj TerraformRegistry.AzureBlob/
COPY TerraformRegistry.Models/TerraformRegistry.Models.csproj TerraformRegistry.Models/
COPY TerraformRegistry.Migrations/TerraformRegistry.Migrations.csproj TerraformRegistry.Migrations/
COPY TerraformRegistry.PostgreSQL/TerraformRegistry.PostgreSQL.csproj TerraformRegistry.PostgreSQL/
COPY TerraformRegistry.S3/TerraformRegistry.S3.csproj TerraformRegistry.S3/
COPY TerraformRegistry.Tests/TerraformRegistry.Tests.csproj TerraformRegistry.Tests/

# Restore using the solution file
RUN dotnet restore terraform-registry.sln

# Copy the rest of the source code
COPY . .

WORKDIR /app/TerraformRegistry
RUN dotnet build TerraformRegistry.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish TerraformRegistry.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine@sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a AS final
WORKDIR /app
ENV TF_REG_Sqlite__ConnectionString="Data Source=/data/terraform.db"
# Security floors for Alpine fixes the digest-pinned base has not picked up yet.
# Use minimum revisions (>=), never exact ones: Alpine deletes superseded
# revisions from its mirrors, so an exact pin breaks the build on the next patch.
# Once a base-image digest refresh ships the fix, the floor is a no-op; remove it.
RUN apk add --no-cache 'busybox>=1.37.0-r32' 'busybox-binsh>=1.37.0-r32' 'ssl_client>=1.37.0-r32'
COPY --from=publish /app/publish .
COPY --from=terraform-config-inspect /out/terraform-config-inspect /usr/local/bin/terraform-config-inspect
RUN mkdir -p /app/modules /app/providers /data && chown app:app /app/modules /app/providers /data
COPY --from=frontend /app/TerraformRegistry/web-src/.output/public /app/web
USER app
ENTRYPOINT ["dotnet", "TerraformRegistry.dll"]
