<#

  .SYNOPSIS
  Compares the slot-specific settings of an Azure App Service deployment slot against its production slot.

  .DESCRIPTION
  Differing slot-specific settings force the previous production instance to restart at the end of a slot swap, while Azure
  is still routing some requests to it, which returns HTTP 503 errors until the application reloads. This script fails if any
  slot-specific app setting or connection string differs between the two slots. Values are compared but never reported, since
  they may contain secrets.

  .EXAMPLE
  ./Compare-SlotSettings.ps1 -Site GoldSimWeb -ResourceGroup Production -Slot staging

#>
param(
  [Parameter(Mandatory)][string]$Site,
  [Parameter(Mandatory)][string]$ResourceGroup,
  [Parameter(Mandatory)][string]$Slot
)

# Establish variables
$siteArguments = @('--name', $Site, '--resource-group', $ResourceGroup)
$mismatches = 0

# Compare each slot-specific setting across both slots, reporting names but never values
function Compare-Settings([string]$label, [object[]]$production, [object[]]$deploymentSlot) {
  $names = @($production + $deploymentSlot | Where-Object slotSetting | Select-Object -ExpandProperty name -Unique)
  foreach ($name in $names) {
    $productionSetting = $production | Where-Object name -ceq $name
    $deploymentSlotSetting = $deploymentSlot | Where-Object name -ceq $name
    if (-not $productionSetting.slotSetting -or -not $deploymentSlotSetting.slotSetting -or $productionSetting.value -cne $deploymentSlotSetting.value) {
      Write-Output "::error title=Slot settings differ::The slot-specific $label '$name' differs between the production and $Slot slots. This restarts the previous production instance during the swap, causing HTTP 503 errors."
      $script:mismatches++
    }
  }
}

# Retrieve and compare the settings for each slot
foreach ($type in @('appsettings', 'connection-string')) {
  $production = @(az webapp config $type list @siteArguments | ConvertFrom-Json)
  if ($LASTEXITCODE -ne 0) { exit 1 }
  $deploymentSlot = @(az webapp config $type list @siteArguments --slot $Slot | ConvertFrom-Json)
  if ($LASTEXITCODE -ne 0) { exit 1 }
  Compare-Settings $type $production $deploymentSlot
}

# Report status
if ($mismatches -gt 0) {
  exit 1
}
Write-Output "Slot-specific settings match."