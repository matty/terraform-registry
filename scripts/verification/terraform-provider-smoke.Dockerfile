FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e

# These tools generate and verify the signed fabricated provider fixture. This
# image is used only by the portable certification harness, never released.
# The SDK base is digest-pinned and this Alpine v3.24 tool set is pinned to the
# exact package revisions recorded in docs/build-inputs.md. Keep this list in
# sync with that record so a certificate rerun cannot silently pick up a newer
# helper tool.
RUN apk add --no-cache \
    bash=5.3.9-r1 \
    gnupg=2.4.9-r1 \
    openssl=3.5.9-r0 \
    python3=3.14.10-r1

RUN mkdir -p /tmp/nuget /tmp/smoke-home \
    && chown -R app:app /tmp/nuget /tmp/smoke-home
ENV HOME=/tmp/smoke-home \
    NUGET_PACKAGES=/tmp/nuget
WORKDIR /src
COPY --chown=app:app . /src
USER app
