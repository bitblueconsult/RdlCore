FROM mcr.microsoft.com/dotnet/sdk:10.0

RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src

COPY artifacts/ ./artifacts/
COPY tests/RdlCore.Chart.PackageTests/*.cs tests/RdlCore.Chart.PackageTests/
COPY tests/RdlCore.Chart.PackageTests/*.csproj tests/RdlCore.Chart.PackageTests/
COPY tests/RdlCore.Chart.PackageTests/NuGet.config tests/RdlCore.Chart.PackageTests/
COPY tests/RdlCore.ComparisonHarness/Fixtures/ tests/RdlCore.ComparisonHarness/Fixtures/
COPY tests/RdlCore.TestSupport/ tests/RdlCore.TestSupport/

RUN dotnet restore tests/RdlCore.Chart.PackageTests/RdlCore.Chart.PackageTests.csproj --force

ENTRYPOINT ["dotnet", "test", "tests/RdlCore.Chart.PackageTests/RdlCore.Chart.PackageTests.csproj", "-c", "Debug", "--no-restore", "--logger", "console;verbosity=minimal"]
