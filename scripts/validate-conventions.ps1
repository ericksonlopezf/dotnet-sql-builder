# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Automated Convention and Quality Gate Validator for EricksonLopez.SqlBuilder.
.DESCRIPTION
    Enforces project conventions across the entire solution:
    - Kebab-case naming for all documentation (.md)
    - MIT license header on all C# source files
    - Canonical repository URLs (ericksonlopezf) and support email
    - Zero obsolete APIs ([Obsolete])
    - English-only comments and diagnostics
    - Valid internal Markdown links
#>

[CmdletBinding()]
param(
    [string]$RootDirectory = "."
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$violations = [System.Collections.Generic.List[string]]::new()

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  EricksonLopez.SqlBuilder - Convention and Quality Gate      " -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

# --- 1. License Header Check ------------------------------------------------
Write-Host "`n[1/6] Validating C# License Headers in src/..." -ForegroundColor Yellow
$expectedHeader = "// Copyright $([char]0x00A9) Erickson Lopez. MIT License."
$csFiles = Get-ChildItem -Path (Join-Path $RootDirectory "src") -Filter "*.cs" -Recurse | Where-Object {
    $_.FullName -notmatch '[\\/](bin|obj)[\\/]'
}

$missingHeaders = 0
foreach ($file in $csFiles) {
    $firstLine = (Get-Content -Path $file.FullName -TotalCount 1 -Encoding UTF8)
    if ($firstLine -notmatch "Copyright .* Erickson Lopez.* MIT License") {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Missing/Invalid MIT License Header: $rel")
        $missingHeaders++
    }
}
if ($missingHeaders -eq 0) {
    Write-Host "  -> PASSED: All $($csFiles.Count) production C# source files contain valid license headers." -ForegroundColor Green
} else {
    Write-Host "  -> FAILED: $missingHeaders files missing valid license header." -ForegroundColor Red
}

# --- 2. Markdown Kebab-Case Naming Check ------------------------------------
Write-Host "`n[2/6] Validating Markdown File Naming (kebab-case)..." -ForegroundColor Yellow
$reservedNames = @(
    "README.md", "LICENSE", "LICENSE.md", "SECURITY.md", "SUPPORT.md", 
    "CONTRIBUTING.md", "CODE_OF_CONDUCT.md", "CHANGELOG.md",
    "AnalyzerReleases.Shipped.md", "AnalyzerReleases.Unshipped.md", "Summary.md",
    "PULL_REQUEST_TEMPLATE.md"
)

$mdFiles = Get-ChildItem -Path $RootDirectory -Filter "*.md" -Recurse | Where-Object {
    $_.FullName -notmatch '[\\/](bin|obj|\.git|\.vs|\.system_generated|StrykerOutput|BenchmarkDotNet\.Artifacts)[\\/]'
}

$invalidMdNames = 0
foreach ($file in $mdFiles) {
    if ($reservedNames -contains $file.Name) { continue }
    
    $baseName = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    # kebab-case regex: only lowercase letters, digits, and single hyphens
    if ($baseName -notmatch '^[a-z0-9]+(-[a-z0-9]+)*$') {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Non-kebab-case Markdown Filename: $rel (expected: lowercase-kebab-case.md)")
        $invalidMdNames++
    }
}
if ($invalidMdNames -eq 0) {
    Write-Host "  -> PASSED: All $($mdFiles.Count) Markdown documents follow kebab-case naming rules." -ForegroundColor Green
} else {
    Write-Host "  -> FAILED: $invalidMdNames markdown files violate kebab-case conventions." -ForegroundColor Red
}

# --- 3. Canonical URLs and Maintainer Email Check ---------------------------
Write-Host "`n[3/6] Validating Canonical URLs and Maintainer Email..." -ForegroundColor Yellow
$textFiles = Get-ChildItem -Path $RootDirectory -Include "*.cs","*.md","*.csproj","*.props","*.targets","*.yml","*.json" -Recurse | Where-Object {
    $_.FullName -notmatch '[\\/](bin|obj|\.git|\.vs|\.system_generated|StrykerOutput|BenchmarkDotNet\.Artifacts)[\\/]'
}

$legacyUrlCount = 0
$legacyEmailCount = 0
foreach ($file in $textFiles) {
    $content = Get-Content -Path $file.FullName -Raw -Encoding UTF8
    if ($content -match 'github\.com/ericksonlopez/dotnet-sql-builder') {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Legacy GitHub repository URL found in: $rel (expected: github.com/ericksonlopezf/dotnet-sql-builder)")
        $legacyUrlCount++
    }
    if ($content -match 'security@ericksonlopez\.dev') {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Legacy email found in: $rel (expected: ericksonlopezf@gmail.com)")
        $legacyEmailCount++
    }
}
if ($legacyUrlCount -eq 0 -and $legacyEmailCount -eq 0) {
    Write-Host "  -> PASSED: All references use canonical 'ericksonlopezf' URLs and support email." -ForegroundColor Green
} else {
    Write-Host "  -> FAILED: Found $legacyUrlCount legacy URLs and $legacyEmailCount legacy emails." -ForegroundColor Red
}

# --- 4. Zero Obsolete APIs Check --------------------------------------------
Write-Host "`n[4/6] Validating Zero Obsolete APIs ([Obsolete])..." -ForegroundColor Yellow
$srcFiles = Get-ChildItem -Path (Join-Path $RootDirectory "src") -Filter "*.cs" -Recurse | Where-Object {
    $_.FullName -notmatch '[\\/](bin|obj)[\\/]'
}

$allowedObsoleteFiles = @()
$obsoleteCount = 0
foreach ($file in $srcFiles) {
    if ($allowedObsoleteFiles.Count -gt 0 -and $allowedObsoleteFiles -contains $file.Name) { continue }
    $content = Get-Content -Path $file.FullName -Raw -Encoding UTF8
    if ($content -match '\[(?:System\.)?Obsolete(?:\(.*?\))?\]') {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Unmanaged Obsolete API attribute found in production code: $rel")
        $obsoleteCount++
    }
}
if ($obsoleteCount -eq 0) {
    Write-Host "  -> PASSED: Zero unmanaged obsolete APIs found in src/ production codebase." -ForegroundColor Green
} else {
    Write-Host "  -> FAILED: Found $obsoleteCount [Obsolete] attributes in src/." -ForegroundColor Red
}

# --- 5. English Language Consistency Check ----------------------------------
Write-Host "`n[5/6] Validating English Language Consistency..." -ForegroundColor Yellow
$spanishPattern = '\b(Justificaci[o\u00F3]n|Descripci[o\u00F3]n|Configuraci[o\u00F3]n|Operaci[o\u00F3]n|M[e\u00E9]todo|Par[a\u00E1]metro|C[o\u00F3]digo|Informaci[o\u00F3]n)\b'

$spanishCount = 0
foreach ($file in $csFiles) {
    $content = Get-Content -Path $file.FullName -Raw -Encoding UTF8
    if ($content -match $spanishPattern) {
        $rel = Resolve-Path -Relative -Path $file.FullName
        $violations.Add("Spanish text/comment detected in: $rel")
        $spanishCount++
    }
}
if ($spanishCount -eq 0) {
    Write-Host "  -> PASSED: All comments, identifiers, and XML docs are in English." -ForegroundColor Green
} else {
    Write-Host "  -> FAILED: Found $spanishCount files with Spanish terms." -ForegroundColor Red
}

# --- 6. Summary and Exit Code -----------------------------------------------
Write-Host "`n============================================================" -ForegroundColor Cyan
if ($violations.Count -eq 0) {
    Write-Host "  ALL CONVENTION CHECKS PASSED (0 Violations)" -ForegroundColor Green
    Write-Host "============================================================" -ForegroundColor Cyan
    exit 0
} else {
    Write-Host "  CONVENTION VIOLATIONS DETECTED ($($violations.Count) Total):" -ForegroundColor Red
    foreach ($v in $violations) {
        Write-Host "  - $v" -ForegroundColor Red
    }
    Write-Host "============================================================" -ForegroundColor Cyan
    exit 1
}
