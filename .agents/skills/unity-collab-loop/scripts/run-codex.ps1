<#
.SYNOPSIS
  Invokes the Windows Desktop App bundled Codex CLI (`codex.exe`) from Antigravity.
.DESCRIPTION
  Dynamically resolves the latest OpenAI.Codex MSIX installation so desktop app updates
  never break the workflow. Supports UTF-8 prompts via file or parameter, multi-turn
  `resume --last`, and structured output capture.
#>
[CmdletBinding()]
param(
    [string]$Prompt,
    [string]$PromptFile,
    [string]$ProjectPath,
    [ValidateSet('read-only', 'workspace-write', 'danger-full-access')]
    [string]$Sandbox = 'workspace-write',
    [ValidateSet('never', 'on-request')]
    [string]$ApprovalPolicy = 'never',
    [switch]$NoTrust,
    [string]$Model,
    [string]$ResumeSessionId,
    [switch]$ResumeLast,
    [switch]$Review,
    [string]$OutputFile,
    [switch]$Json,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

# Ensure UTF-8 I/O so Chinese prompts and logs never garble on Windows PowerShell 5.1
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[Console]::InputEncoding = $utf8NoBom
[Console]::OutputEncoding = $utf8NoBom
$OutputEncoding = $utf8NoBom

function Resolve-CodexExe {
    $cmd = Get-Command 'codex' -ErrorAction SilentlyContinue
    if ($cmd -and (Test-Path $cmd.Source)) {
        return $cmd.Source
    }

    $pkg = Get-AppxPackage -Name 'OpenAI.Codex' -ErrorAction SilentlyContinue |
        Sort-Object Version -Descending |
        Select-Object -First 1

    if ($pkg -and $pkg.InstallLocation) {
        $candidate = Join-Path $pkg.InstallLocation 'app\resources\codex.exe'
        if (Test-Path $candidate) {
            return $candidate
        }
    }

    throw 'Unable to locate codex.exe (neither in PATH nor in OpenAI.Codex Windows Desktop App).'
}

function Quote-Arg([string]$Value) {
    if ($null -eq $Value) { return '""' }
    if ($Value -notmatch '[\s"]') { return $Value }
    $escaped = $Value -replace '(\\*)"', '$1$1\"'
    $escaped = $escaped -replace '(\\+)$', '$1$1'
    return '"' + $escaped + '"'
}

$codexExe = Resolve-CodexExe

if (-not $ProjectPath) {
    # Default to Link_Unity6 repo root (4 levels up from .agents/skills/unity-collab-loop/scripts)
    $ProjectPath = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
} else {
    $ProjectPath = (Resolve-Path $ProjectPath).Path
}

# Load prompt text if provided
$promptText = $null
if ($PromptFile) {
    if (-not (Test-Path $PromptFile)) {
        throw "PromptFile not found: $PromptFile"
    }
    $promptText = [System.IO.File]::ReadAllText((Resolve-Path $PromptFile).Path, $utf8NoBom)
} elseif ($Prompt) {
    $promptText = $Prompt
}

if (-not $Review -and [string]::IsNullOrWhiteSpace($promptText)) {
    throw 'Please provide -Prompt or -PromptFile (or use -Review).'
}

# Build argument list
$argList = New-Object System.Collections.Generic.List[string]
$argList.Add('exec')

if ($Review) {
    $argList.Add('review')
} elseif ($ResumeLast) {
    $argList.Add('resume')
    $argList.Add('--last')
} elseif ($ResumeSessionId) {
    $argList.Add('resume')
    $argList.Add($ResumeSessionId)
}

if (-not $ResumeLast -and -not $ResumeSessionId -and -not $Review) {
    if (-not $NoTrust) {
        $argList.Add('--trust')
    }
    $argList.Add('-C')
    $argList.Add($ProjectPath)
    $argList.Add('-s')
    $argList.Add($Sandbox)
}

if ($ApprovalPolicy) {
    $argList.Add('-c')
    $argList.Add("approval_policy=`"$ApprovalPolicy`"")
}

if ($Model) {
    $argList.Add('-m')
    $argList.Add($Model)
}

if ($Json) {
    $argList.Add('--json')
}

if ($OutputFile) {
    $outDir = Split-Path -Parent $OutputFile
    if ($outDir -and -not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    }
    $argList.Add('-o')
    $argList.Add($OutputFile)
}

if (-not $Review) {
    # Read prompt from stdin via '-' to preserve UTF-8, quotes, and multiline formatting
    $argList.Add('-')
}

if ($DryRun) {
    Write-Output "CODEX_EXE=$codexExe"
    Write-Output "PROJECT_PATH=$ProjectPath"
    Write-Output ("ARGS=" + (($argList | ForEach-Object { Quote-Arg $_ }) -join ' '))
    exit 0
}

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $codexExe
$psi.WorkingDirectory = $ProjectPath
$psi.Arguments = (($argList | ForEach-Object { Quote-Arg $_ }) -join ' ')
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.StandardOutputEncoding = $utf8NoBom
$psi.StandardErrorEncoding = $utf8NoBom

$proc = New-Object System.Diagnostics.Process
$proc.StartInfo = $psi

if (-not $proc.Start()) {
    throw "Failed to start $codexExe"
}

if (-not $Review) {
    $stdinWriter = New-Object System.IO.StreamWriter($proc.StandardInput.BaseStream, $utf8NoBom)
    $stdinWriter.Write($promptText)
    $stdinWriter.Flush()
    $stdinWriter.Close()
} else {
    $proc.StandardInput.Close()
}

$stdoutTask = $proc.StandardOutput.ReadToEndAsync()
$stderrTask = $proc.StandardError.ReadToEndAsync()
$proc.WaitForExit()

$stdoutText = $stdoutTask.Result
$stderrText = $stderrTask.Result

if ($stdoutText) { Write-Output $stdoutText }
if ($stderrText) { [Console]::Error.WriteLine($stderrText) }

exit $proc.ExitCode
