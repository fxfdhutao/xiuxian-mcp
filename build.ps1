$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:exe "/out:$PSScriptRoot\Reader.exe" /r:System.Web.Extensions.dll "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationClient.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "$PSScriptRoot\Reader.cs"
if ($LASTEXITCODE) { throw "Build failed" }
