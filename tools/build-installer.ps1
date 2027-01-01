$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repositoryRoot "src\Sudoku.App\Sudoku.App.csproj"
$coreProject = Join-Path $repositoryRoot "src\Sudoku.Core\Sudoku.Core.csproj"
$buildPropsPath = Join-Path $repositoryRoot "Directory.Build.props"
$publishDirectory = Join-Path $repositoryRoot "artifacts\publish\win-x64"
$installerDirectory = Join-Path $repositoryRoot "artifacts\installer"
$installerScript = Join-Path $repositoryRoot "installer\Sudoku.iss"

[xml]$buildProps = Get-Content -Raw $buildPropsPath
$version = [string]$buildProps.Project.PropertyGroup.Version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "Could not read the application version from Directory.Build.props."
}

$dotnet = $env:DOTNET_EXE
if ([string]::IsNullOrWhiteSpace($dotnet)) {
    $userDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
    if (Test-Path $userDotnet) {
        $dotnet = $userDotnet
    }
    else {
        $dotnetCommand = Get-Command dotnet.exe -ErrorAction SilentlyContinue
        if ($null -ne $dotnetCommand) {
            $dotnet = $dotnetCommand.Source
        }
    }
}

if ([string]::IsNullOrWhiteSpace($dotnet) -or -not (Test-Path $dotnet)) {
    throw "Install the .NET 10 SDK or set DOTNET_EXE to its dotnet.exe path."
}

$compiler = $env:INNO_SETUP_COMPILER
if ([string]::IsNullOrWhiteSpace($compiler)) {
    $compilerCandidates = @(
        (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
        (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
    )
    $compiler = $compilerCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if ([string]::IsNullOrWhiteSpace($compiler) -or -not (Test-Path $compiler)) {
    throw "Install Inno Setup 6 or set INNO_SETUP_COMPILER to the full path of ISCC.exe."
}

Push-Location $repositoryRoot
try {
    New-Item -ItemType Directory -Path $installerDirectory -Force | Out-Null

    & $dotnet build $coreProject `
        --configuration Release `
        --framework net10.0-windows `
        --no-incremental
    if ($LASTEXITCODE -ne 0) {
        throw "The Windows-targeted Core build failed with exit code $LASTEXITCODE."
    }

    & $dotnet publish $appProject `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --output $publishDirectory
    if ($LASTEXITCODE -ne 0) {
        throw "The self-contained Windows publish failed with exit code $LASTEXITCODE."
    }

    if (-not (Test-Path (Join-Path $publishDirectory "Sudoku.App.exe"))) {
        throw "The publish completed without producing Sudoku.App.exe."
    }

    & $compiler "/DAppVersion=$version" $installerScript
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
