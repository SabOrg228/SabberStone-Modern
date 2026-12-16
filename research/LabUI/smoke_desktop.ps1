param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$button = [System.Windows.Automation.PropertyCondition]::new(
    [System.Windows.Automation.AutomationElement]::NameProperty, 'Check decks')
$app = Start-Process -FilePath $Executable -PassThru -WindowStyle Hidden
try {
    $deadline = (Get-Date).AddSeconds(45)
    do {
        Start-Sleep -Milliseconds 500
        $app.Refresh()
        if ($app.HasExited) { throw "Lab exited with $($app.ExitCode)" }
        if ($app.MainWindowHandle -eq 0) { continue }
        $window = [System.Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
        $control = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $button)
        if ($control) { break }
    } while ((Get-Date) -lt $deadline)
    if (-not $control) { throw 'Lab did not render Check decks' }
    foreach ($name in 'Tournaments', ([char]0x2190 + ' Back to experiments'), 'Check decks') {
        $filter = [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::NameProperty, $name)
        $deadline = (Get-Date).AddSeconds(5)
        do {
            Start-Sleep -Milliseconds 100
            $item = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $filter)
        } until ($item -or (Get-Date) -ge $deadline)
        if (-not $item) { throw "Missing control: $name" }
        if ($name -ne 'Check decks') {
            $item.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        }
    }
    Write-Output 'Returned from tournaments to experiments.'
    $server = Get-CimInstance Win32_Process -Filter "ParentProcessId = $($app.Id) AND Name = 'LabServer.exe'"
    if (-not $server) { throw 'Lab server missing' }
    Write-Output 'Desktop rendered Check decks.'
} finally {
    if (-not $app.HasExited) {
        if (-not $app.CloseMainWindow() -or -not $app.WaitForExit(10000)) { $app.Kill() }
    }
}
if ($server) {
    $process = Get-Process -Id $server.ProcessId -ErrorAction SilentlyContinue
    if ($process -and -not $process.WaitForExit(10000)) { throw 'Lab server still running' }
    Write-Output 'Lab server stopped.'
}
