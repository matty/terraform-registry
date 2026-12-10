FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e

# These tools generate and verify the signed fabricated provider fixture. This
# image is used only by the portable certification harness, never released.
# The SDK base is digest-pinned and this Alpine v3.24 tool set is pinned to the
# upstream release series recorded in docs/build-inputs.md (apk `~` match).
# Exact revisions are deliberately not pinned: Alpine removes superseded
# revisions from its mirrors as soon as a patch ships, which broke every build
# until the pins were hand-edited. A series pin still blocks an unreviewed
# upstream version jump while accepting Alpine security rebuilds.
RUN apk add --no-cache \
    bash~5.3 \
    gnupg~2.4 \
    openssl~3.5 \
    python3~3.14

RUN mkdir -p /tmp/nuget /tmp/smoke-home \
    && chown -R app:app /tmp/nuget /tmp/smoke-home
ENV HOME=/tmp/smoke-home \
    NUGET_PACKAGES=/tmp/nuget
WORKDIR /src
COPY --chown=app:app . /src
USER app
