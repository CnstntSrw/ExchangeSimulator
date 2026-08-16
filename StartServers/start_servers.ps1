# Start Alpha/Beta/Gamma servers and record PIDs to servers_pids.json
# Usage: powershell -ExecutionPolicy Bypass -File .\start_servers.ps1

$servers = @(
	@{ Name = 'Alpha'; Project = 'AlphaServer'; Url = 'http://localhost:5001'; Log = 'logs/alpha.log'; Err = 'logs/alpha.err' },
	@{ Name = 'Beta';  Project = 'BetaServer';  Url = 'http://localhost:5002'; Log = 'logs/beta.log';  Err = 'logs/beta.err'  },
	@{ Name = 'Gamma'; Project = 'GammaServer'; Url = 'http://localhost:5003'; Log = 'logs/gamma.log'; Err = 'logs/gamma.err' }
)

$pidFile = 'servers_pids.json'
New-Item -ItemType Directory -Path 'logs' -Force | Out-Null

# Load existing pids if any
$existingPids = @()
if (Test-Path $pidFile) {
	try { $existingPids = Get-Content $pidFile -Raw | ConvertFrom-Json } catch { $existingPids = @() }
}

$started = @()

foreach ($s in $servers) {
	$isRunning = $false
	if ($existingPids) {
		foreach ($ep in $existingPids) {
			if ($ep.Project -eq $s.Project) {
				try { Get-Process -Id $ep.Pid -ErrorAction Stop | Out-Null; Write-Output "$($s.Name) already running (PID $($ep.Pid))"; $started += $ep; $isRunning = $true; break } catch { }
			}
		}
	}

	if ($isRunning) { continue }

	$args = "run --project $($s.Project) --urls $($s.Url)"
	Write-Output "Starting $($s.Name): dotnet $args"
	$proc = Start-Process -FilePath 'dotnet' -ArgumentList $args -RedirectStandardOutput $s.Log -RedirectStandardError $s.Err -NoNewWindow -PassThru
	Start-Sleep -Milliseconds 200
	Write-Output "Started $($s.Name) (PID $($proc.Id)); logs: $($s.Log)"

	$started += [PSCustomObject]@{
		Name = $s.Name
		Project = $s.Project
		Pid = $proc.Id
		Url = $s.Url
		Log = $s.Log
		Err = $s.Err
	}
}

# Save PIDs
$started | ConvertTo-Json -Depth 3 | Out-File -Encoding UTF8 $pidFile
Write-Output "Saved PID file: $pidFile"
Write-Output "To stop servers: powershell -ExecutionPolicy Bypass -File .\stop_servers.ps1"
