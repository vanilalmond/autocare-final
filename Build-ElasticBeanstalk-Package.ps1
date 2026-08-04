$ErrorActionPreference = "Stop"

$projectRoot = $PSScriptRoot
$projectFile = Join-Path $projectRoot "AutoCare.csproj"
$publishFolder = Join-Path $projectRoot "AutoCare-EB-Publish"
$zipPath = Join-Path $projectRoot "AutoCare-EB-Deployment.zip"

Write-Host "AUTOCARE ELASTIC BEANSTALK PACKAGE BUILD"
Write-Host "Project: $projectFile"
Write-Host "Publish folder: $publishFolder"
Write-Host "ZIP output: $zipPath"
Write-Host ""

if (-not (Test-Path -LiteralPath $projectFile)) {
    throw "AutoCare.csproj was not found at: $projectFile"
}

# Remove the previous publish directory and deployment ZIP.
Remove-Item `
    -LiteralPath $publishFolder `
    -Recurse `
    -Force `
    -ErrorAction SilentlyContinue

Remove-Item `
    -LiteralPath $zipPath `
    -Force `
    -ErrorAction SilentlyContinue

# Publish the main ASP.NET Core application.
dotnet publish $projectFile `
    -c Release `
    -o $publishFolder `
    --self-contained false

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

# Remove directories that are source code, deployment resources,
# migration utilities, or separate Lambda build outputs.
$directoriesToRemove = @(
    "publish",
    "Serverless",
    "bin",
    "obj",
    ".vs",
    "AutoCare-EB-Publish",
    "CloudConfigurationTemplates",
    "IamTemplates",
    "ProductionMigration"
)

foreach ($directoryName in $directoriesToRemove) {
    $directoryPath = Join-Path $publishFolder $directoryName

    if (Test-Path -LiteralPath $directoryPath) {
        Write-Host "Removing forbidden folder: $directoryName"

        Remove-Item `
            -LiteralPath $directoryPath `
            -Recurse `
            -Force
    }
}

# Remove files that are not required by the deployed application.
$filesToRemove = @(
    "appsettings.Development.json",
    "appsettings.S3.example.json",
    "aws-beanstalk-tools-defaults.json",
    "iam-media-asset-policy.json",
    "s3-cors.json"
)

foreach ($fileName in $filesToRemove) {
    $filePath = Join-Path $publishFolder $fileName

    if (Test-Path -LiteralPath $filePath) {
        Write-Host "Removing unnecessary file: $fileName"

        Remove-Item `
            -LiteralPath $filePath `
            -Force
    }
}

# Remove debugging-symbol files.
Get-ChildItem `
    -LiteralPath $publishFolder `
    -Recurse `
    -File `
    -Filter "*.pdb" |
    Remove-Item -Force

# Create the Elastic Beanstalk Procfile.
$procfilePath = Join-Path $publishFolder "Procfile"

Set-Content `
    -LiteralPath $procfilePath `
    -Value "web: dotnet AutoCare.dll" `
    -NoNewline `
    -Encoding ascii

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$resolvedPublishFolder = (
    Resolve-Path -LiteralPath $publishFolder
).Path

$archive = [System.IO.Compression.ZipFile]::Open(
    $zipPath,
    [System.IO.Compression.ZipArchiveMode]::Create
)

try {
    Get-ChildItem `
        -LiteralPath $resolvedPublishFolder `
        -Recurse `
        -File |
    Where-Object {
        $relativeCandidate = $_.FullName.Substring(
            $resolvedPublishFolder.Length
        )

        $relativeCandidate = $relativeCandidate.TrimStart(
            [char[]]@('\', '/')
        )

        # Final safeguard against unwanted deployment folders.
        $relativeCandidate -notmatch `
            '^(publish|Serverless|bin|obj|\.vs|AutoCare-EB-Publish|CloudConfigurationTemplates|IamTemplates|
            ProductionMigration)[\\/]'
    } |
    ForEach-Object {
        $relativePath = $_.FullName.Substring(
            $resolvedPublishFolder.Length
        )

        $relativePath = $relativePath.TrimStart(
            [char[]]@('\', '/')
        )
        $entryName = $relativePath -replace '\\', '/'

        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive,
            $_.FullName,
            $entryName,
            [System.IO.Compression.CompressionLevel]::Optimal
        ) | Out-Null
    }
}
finally {
    if ($null -ne $archive) {
        $archive.Dispose()
    }
}

if (-not (Test-Path -LiteralPath $zipPath)) {
    throw "The deployment ZIP was not created."
}

$zipInfo = Get-Item -LiteralPath $zipPath

Write-Host ""
Write-Host "ZIP created successfully:"
Write-Host $zipInfo.FullName
Write-Host "ZIP size: $([math]::Round($zipInfo.Length / 1MB, 2)) MB"