# Default recipe: list available commands
default:
    @just --list

# Install .NET SDKs and global tools
bootstrap:
    curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
    chmod +x /tmp/dotnet-install.sh
    /tmp/dotnet-install.sh --channel 9.0
    /tmp/dotnet-install.sh --channel 10.0
    export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH" && dotnet tool install -g roslynator.dotnet.cli || dotnet tool update -g roslynator.dotnet.cli
    @echo "Ensure ~/.dotnet and ~/.dotnet/tools are in your PATH"

# Restore NuGet packages
restore:
    dotnet restore

# Build the plugin
build:
    dotnet build --no-restore

# Run all tests
test:
    dotnet test --no-build

# Run a single test by name
test-one NAME:
    dotnet test --no-build --filter "FullyQualifiedName~{{NAME}}"

# Auto-fix formatting and analyzer issues
fix:
    dotnet format
    dotnet roslynator fix

# Check code formatting (fails if unformatted)
format-check:
    dotnet format --verify-no-changes

# Auto-fix formatting only
format:
    dotnet format

# Run analyzers/linting
lint:
    dotnet build --no-restore /p:TreatWarningsAsErrors=true /p:EnforceCodeStyleInBuild=true

# Clean build artifacts
clean:
    dotnet clean

# Publish release build
publish:
    dotnet publish --no-restore -c Release -f net9.0
    dotnet publish --no-restore -c Release -f net10.0

# Full CI pipeline (mirrors GitHub Actions)
ci: restore format-check lint build test
