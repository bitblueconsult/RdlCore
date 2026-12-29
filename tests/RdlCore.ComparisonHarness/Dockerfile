FROM mcr.microsoft.com/dotnet/sdk:10.0

RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src

COPY artifacts/ ./artifacts/
COPY tests/RdlCore.ComparisonHarness/*.cs tests/RdlCore.ComparisonHarness/
COPY tests/RdlCore.ComparisonHarness/*.csproj tests/RdlCore.ComparisonHarness/
COPY tests/RdlCore.ComparisonHarness/NuGet.config tests/RdlCore.ComparisonHarness/
COPY tests/RdlCore.ComparisonHarness/unsupported.md tests/RdlCore.ComparisonHarness/
COPY tests/RdlCore.ComparisonHarness/Fixtures/ tests/RdlCore.ComparisonHarness/Fixtures/
COPY tests/RdlCore.TestSupport/ tests/RdlCore.TestSupport/

RUN dotnet restore tests/RdlCore.ComparisonHarness/RdlCore.ComparisonHarness.csproj --force \
    && dotnet build tests/RdlCore.ComparisonHarness/RdlCore.ComparisonHarness.csproj -c Debug --no-restore

ENTRYPOINT ["dotnet", "tests/RdlCore.ComparisonHarness/bin/Debug/net10.0/RdlCore.ComparisonHarness.dll", "render", "--root", "/out"]
