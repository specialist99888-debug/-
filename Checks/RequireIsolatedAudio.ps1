# A render-only worker must not be attached to a physical output.
# Treat a missing device query as an error. Never adjust Windows volume.
$ErrorActionPreference='Stop'
if(!$IsWindows){throw "The capture driver requires a Windows render worker."}
if(!('PineValidation.Outputs' -as [type])){
    Add-Type -Namespace PineValidation -Name Outputs -MemberDefinition @"
[System.Runtime.InteropServices.DllImport("winmm.dll",ExactSpelling=true)]
public static extern uint waveOutGetNumDevs();
"@
}
if([PineValidation.Outputs]::waveOutGetNumDevs() -ne 0){
    throw "File mixing disabled on machines with audio outputs. Use CheckFM.ps1 without -IsolatedMix."
}
