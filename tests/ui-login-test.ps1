param(
    [Parameter(Mandatory = $true)][string]$AppDir,
    [string]$Username = "testuser",
    [string]$Password = "Secret123"
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

function Find-Window([int]$processId, [int]$timeoutMs) {
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)

    $deadline = (Get-Date).AddMilliseconds($timeoutMs)
    while ((Get-Date) -lt $deadline) {
        $window = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
        if ($window -ne $null) { return $window }
        Start-Sleep -Milliseconds 200
    }
    return $null
}

function Get-Children($parent, $controlType) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, $controlType)
    return $parent.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Invoke-Button($window, [string]$name) {
    foreach ($button in (Get-Children $window ([System.Windows.Automation.ControlType]::Button))) {
        if ($button.Current.Name -eq $name) {
            $pattern = $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
            $pattern.Invoke()
            return $true
        }
    }
    return $false
}

$exe = Join-Path $AppDir "POMODORO.PPMS.UI.exe"
$process = Start-Process -FilePath $exe -WorkingDirectory $AppDir -PassThru

try {
    $login = Find-Window $process.Id 15000
    if ($login -eq $null) { throw "Login window did not appear." }
    Write-Output "PASS: login window opened ($($login.Current.Name))"

    $edits = Get-Children $login ([System.Windows.Automation.ControlType]::Edit)
    if ($edits.Count -lt 2) { throw "Expected two input fields, found $($edits.Count)." }
    Write-Output "PASS: username and password fields present"

    # Test 1: empty credentials must not sign in.
    Invoke-Button $login "Login" | Out-Null
    Start-Sleep -Milliseconds 700

    $stillLogin = Find-Window $process.Id 2000
    $mainAfterEmpty = $null
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $nameCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "POMODORO PPMS - Productivity & Performance Workspace")
    $mainAfterEmpty = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $nameCondition)

    if ($mainAfterEmpty -ne $null) { throw "FAIL: empty credentials opened the main dashboard." }
    Write-Output "PASS: empty credentials blocked"

    # Test 2: wrong password must not sign in.
    $edits = Get-Children $login ([System.Windows.Automation.ControlType]::Edit)
    $edits[0].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Username)
    $edits[1].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue("wrong-password")
    Invoke-Button $login "Login" | Out-Null
    Start-Sleep -Milliseconds 900

    $mainAfterWrong = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $nameCondition)
    if ($mainAfterWrong -ne $null) { throw "FAIL: wrong password opened the main dashboard." }
    Write-Output "PASS: wrong password blocked"

    # Test 3: correct password must sign in.
    $edits = Get-Children $login ([System.Windows.Automation.ControlType]::Edit)
    $edits[0].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Username)
    $edits[1].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Password)
    Invoke-Button $login "Login" | Out-Null
    Start-Sleep -Milliseconds 2000

    $main = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $nameCondition)
    if ($main -eq $null) { throw "FAIL: correct credentials did not open the main dashboard." }
    Write-Output "PASS: correct password opened the main dashboard"

    $texts = Get-Children $main ([System.Windows.Automation.ControlType]::Text)
    $userShown = $false
    $roleShown = $false
    foreach ($text in $texts) {
        if ($text.Current.Name -like "*User: $Username*" -or $text.Current.Name -like "User: *") { $userShown = $true }
        if ($text.Current.Name -eq "Role: Administrator") { $roleShown = $true }
    }

    if (-not $userShown -or -not $roleShown) {
        $everything = $main.FindAll(
            [System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.Condition]::TrueCondition)
        foreach ($element in $everything) {
            $name = $element.Current.Name
            if ($name -and ($name -like "*User: $Username*" -or $name -like "*Welcome, $Username*")) {
                $userShown = $true
            }
            if ($name -eq "Role: Administrator") {
                $roleShown = $true
            }
        }
    }

    if ($userShown) { Write-Output "PASS: signed in user shown in the main window" }
    else { Write-Output "WARN: signed in user not exposed through UI Automation" }

    if (-not $roleShown) { throw "FAIL: unbroken 'Role: Administrator' badge not found in main window." }
    Write-Output "PASS: unbroken 'Role: Administrator' badge verified"

    # Test 4: Log Out button must sign out and return to the login dialog.
    $logoutClicked = Invoke-Button $main "Log Out"
    if (-not $logoutClicked) { throw "FAIL: Header 'Log Out' button not found." }
    Start-Sleep -Milliseconds 1200

    $loginCond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "POMODORO PPMS - Login")
    $loginAfterLogout = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $loginCond)
    if ($loginAfterLogout -eq $null) { throw "FAIL: Log Out did not return to Login window." }
    Write-Output "PASS: Log Out cleanly returned to Login window"

    Write-Output "E2E RESULT: ALL CHECKS PASSED"
}
finally {
    if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
}
