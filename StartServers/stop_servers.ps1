# Stop servers started by start_servers.ps1
# Usage: powershell -ExecutionPolicy Bypass -File .\stop_servers.ps1

$pidFile = 'servers_pids.json'
if (-not (Test-Path $pidFile)) {
	Write-Output "PID file not found: $pidFile. Nothing to stop."
	exit 0
}

try {
	$entries = Get-Content $pidFile -Raw | ConvertFrom-Json
} catch {
	Write-Output "Failed to read PID file. Removing file and exiting."
	Remove-Item $pidFile -ErrorAction SilentlyContinue
	exit 1
}

foreach ($e in $entries) {
	try {
		Write-Output "Stopping $($e.Name) (PID $($e.Pid))"
		Stop-Process -Id $e.Pid -Force -ErrorAction Stop
		Write-Output "Stopped PID $($e.Pid)"
	} catch {
		Write-Output "Process $($e.Pid) not found or could not be stopped: $($_.Exception.Message)"
	}
}

Remove-Item $pidFile -ErrorAction SilentlyContinue
Write-Output "Removed PID file: $pidFile"
Write-Output "Logs are in the ./logs directory (alpha.log, beta.log, gamma.log)"
