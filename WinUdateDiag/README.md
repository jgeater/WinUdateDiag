# WinUpdateDiag - Windows Update Diagnostic Utility

A comprehensive C# command-line utility for managing, diagnosing, and monitoring Windows Update functionality. Similar to the PSWindowsUpdate PowerShell module.

## Features

- **Configuration Display**: View Windows Update settings, WSUS configuration, service status, and registry key inspection
- **Diagnostics**: Detect and report common Windows Update issues with detailed error handling
- **Update Listing**: List available, pending, applicable, and installed updates with improved error handling for common issues
- **Update History**: View installation history with customizable entry count, Defender update filtering, and automatic exclusion of noisy Microsoft Store packages
- **Driver Update Detection**: Identify driver updates blocked by MDM policies
- **Optional Updates**: Include or exclude optional updates in searches
- **Registry Reporting**: See all registry keys checked and their values for troubleshooting
- **Enhanced Error Messages**: Specific guidance for common errors like 0x80240032
- **Network Testing**: Uses Microsoft's official connectivity test endpoints
- **Feature Update Blocking Detection**: Identifies policies that prevent feature updates
- **MDM Policy Reporting**: Shows all MDM-managed update settings for enterprise environments
- **File Logging**: Automatically log all output to Intune/enterprise log folders for remote troubleshooting

## Requirements

- .NET Framework 4.7.2 or higher
- Windows operating system
- Administrator privileges (recommended for full functionality)
- COM reference to WUApiLib (Windows Update Agent API)

## Installation

1. Build the project in Visual Studio
2. Ensure the following COM reference is added:
   - WUApiLib (Windows Update Agent API Type Library)
   
   To add the reference in Visual Studio:
   - Right-click References → Add Reference
   - Go to COM tab → Type Libraries
   - Select "Windows Update Agent API Type Library" (wuapi.dll)

3. Add the following .NET references:
   - System.Management
   - System.ServiceProcess

## Usage

### Command-Line Options

```
WinUpdateDiag.exe [options]

Options:
  -h, --help                      Show help message
  -c, --config                    Display Windows Update configuration
  -d, --diagnose                  Run diagnostics to detect issues
  -l, --list                      List available updates
  -p, --pending                   List pending (downloaded) updates
  -ap, --applicable               List applicable updates (not installed)
  -dr, --drivers                  List driver updates blocked by MDM policy
  -hi, --history [count]          Show update history (default: 20 entries)
  -hd, --history-defender [count] Show only Defender updates in history
  -hx, --history-exclude-defender Show history excluding Defender updates
  -o, --optional                  Include optional updates when listing
  -v, --verbose                   Show detailed information
  -a, --all                       Run config, diagnostics, and show update history
  -la, --logall                   Run all checks and log output to file
  --store-registry                Run diagnostics and store results in registry (admin only)
```

### Examples

#### Display Configuration
```cmd
WinUpdateDiag.exe --config
```
Shows:
- Auto Update settings
- WSUS server configuration
- Service status (wuauserv, BITS, cryptsvc, msiserver)
- Effective Delivery Optimization settings and their configuration providers, matching `Get-DOConfig -Verbose` output
- Current Delivery Optimization job status (one job per block: FileId, SourceURL, Status, DownloadDuration, DownloadMode, and peer/HTTP byte counters)
- Last update check times
- Registry keys checked with their values (shows which keys exist and their current settings)

#### Run Diagnostics
```cmd
WinUpdateDiag.exe --diagnose
```
Checks:
- Windows Update service status (ERROR if disabled, Warning if stopped)
- BITS service status (ERROR if disabled, Warning if stopped)
- Cryptographic services (ERROR if disabled, Warning if stopped)
- Windows Installer service (ERROR if disabled, Warning if stopped)
- Available disk space
- Pending reboot status
- Update database health
- **Last Windows Update scan status** (success/failure with error codes if failed)
- Network connectivity to Microsoft servers
- System integrity
- Feature update restrictions (deferrals, version targeting)
- Update pause status (Windows Update UI + MDM PauseFeatureUpdates/PauseQualityUpdates)

**What "Last Windows Update Scan Status" Means:**

The diagnostic checks the Windows Update activity from the System event log (Event source: `Microsoft-Windows-WindowsUpdateClient`):

- **Last Windows Update Scan**: Shows the most recent scan or update event
  - Event ID 19: Installation Successful (with timestamp)
  - Event ID 43/44: Scan operations
  - Event ID 20: Installation Failure (with timestamp)

- **Successful Installations**: Displays the most recent successful update installations with details
  - Update name, KB number, or package identifier
  - Up to 3 most recent successes shown
  - Helps verify when the system last received updates

- **7-Day Activity Check ⏰ ERROR**: If NO scan or install activity in past 7 days
  - Critical issue - system has not actively checked for updates
  - Indicates Windows Update service may be disabled or not running
  - Recommendation: Check Update settings, restart Windows Update service, or run manual scan

- **24-Hour Failure Alert ⚠️ ERROR**: If ANY Windows Update installations failed in the past 24 hours
  - Prominently displayed as an error condition requiring attention
  - Shows count of failures with timestamps and error codes
  - Up to 3 most recent failures from last 24 hours
  - Indicates recent update problems that need investigation

- **60-Day Microsoft Updates Check 🔐 ERROR**: If NO Microsoft updates (with KB numbers) installed in past 60 days
  - Indicates system may not be receiving critical security updates
  - KB numbers identify official Microsoft security and quality updates (vs. Store apps)
  - Recommendation includes checking Windows Update settings and running updates manually
  - This is a security-critical check to ensure update currency

- **Recent Failed Installations**: Shows failures from the past 7 days (beyond the urgent 24-hour window)
  - Up to 5 most recent older failures with details
  - Error codes and update names when available
  - Recommendations to check event log or run troubleshooter

- **Scan Activity Detection**: If system has scan events but no install attempts
  - Shows system is actively checking for updates
  - No installations yet may indicate no available updates or pending restart

This event log approach works across all modern Windows versions and provides the most accurate picture of Windows Update activity on your system.

**Service Status Checks:**

The diagnostic checks four critical Windows services:
- Windows Update Service (wuauserv)
- Background Intelligent Transfer Service (BITS)
- Cryptographic Services (cryptsvc)
- Windows Installer Service (msiserver)

Service status is determined by both the **startup type** and the **current running state**:

| Startup Type | Service Running? | Status | Meaning |
|--------------|------------------|--------|---------|
| **Manual** | Yes or No | **Pass ✓** | User-controlled services are acceptable either way |
| **Automatic** | Yes | **Pass ✓** | Working as expected |
| **Automatic** | No | **Error ❌** | Should be running but isn't |
| **Disabled** | Yes or No | **Error ❌** | Must be enabled for Windows Update |
| **Missing** | N/A | **Error ❌** | Service not found on system |

**Key Points:**
- Manual startup services are considered passing regardless of running state (user-controlled)
- Automatic startup services must be running to pass
- Disabled services always fail (must be re-enabled)
- Missing services are treated as errors


#### List Available Updates
```cmd
WinUpdateDiag.exe --list
```
Shows all available security and feature updates.

#### List Available Updates Including Optional
```cmd
WinUpdateDiag.exe --list --optional
```
Includes optional updates like drivers and feature packs.

#### List Pending Updates
```cmd
WinUpdateDiag.exe --pending
```
Shows updates that are downloaded but not yet installed.

#### List Applicable Updates
```cmd
WinUpdateDiag.exe --applicable
```
Shows all updates that are applicable to the system but not yet installed (includes both downloaded and not downloaded updates). Provides a summary showing how many are already downloaded vs. need to be downloaded.

#### List Applicable Updates Including Optional
```cmd
WinUpdateDiag.exe --applicable --optional
```
Includes optional updates (drivers, etc.) in the applicable updates list.

#### List Driver Updates Blocked by MDM Policy
```cmd
WinUpdateDiag.exe --drivers
```
Shows driver updates that are available but blocked by the `ExcludeWUDriversInQualityUpdate` MDM policy. This is useful for:
- Understanding why drivers aren't appearing in regular update searches
- Identifying what drivers would be available without the policy
- Troubleshooting driver update issues on enterprise-managed machines

**Note:** If the MDM policy is enforced at the Windows Update API level, this command may not be able to enumerate the drivers and will provide guidance on alternative methods.

#### View Update History
```cmd
WinUpdateDiag.exe --history 50
```
Displays the last 50 update installation entries (all types).

When viewing all history, Defender updates are shown in **cyan** for easy identification.

#### View Only Defender Updates History
```cmd
WinUpdateDiag.exe --history-defender 30
```
Shows only the last 30 Microsoft Defender definition/security intelligence updates. Useful for:
- Verifying Defender definitions are updating regularly
- Troubleshooting Defender update issues
- Filtering out the frequent Defender updates to see other updates more easily

#### View History Excluding Defender Updates
```cmd
WinUpdateDiag.exe --history-exclude-defender 20
```
Shows the last 20 updates excluding Defender/definition updates. Useful for:
- Viewing quality updates, feature updates, and other important updates
- Reducing clutter from frequent Defender definition updates
- Focusing on system updates that may require reboots

**What counts as a Defender update:**
- Definition Updates for Windows Defender
- Security Intelligence Updates
- Antivirus definition updates
- Windows Malicious Software Removal Tool

**Filtered Updates:**

The following updates and categories are automatically filtered out from history display and failure reporting to focus on actual system updates:

- **All Windows Store App Updates** (Package IDs starting with `9` like `9WZDNCRFJ3P2`, `9NRZT3Q9R3DL`, `9MV0B5HZVk97`, etc.)

  Microsoft Store apps (Zune, music/video apps, games, utilities, etc.) often fail silently or have issues installing due to licensing, store availability, or discontinued services. Since these are not critical to system stability and don't affect Windows Update operations, all Store app failures are automatically excluded from error alerts.

  Store apps will still appear in the update history when they install successfully, but their failures won't clutter error reporting. This keeps the diagnostic focused on actual Windows system, security, and driver updates that matter.

- **App Installer/Desktop App Installer**

  These are Microsoft Store installation support packages that update frequently and are not critical system updates.

These packages are still installed on the system and continue to receive updates, but they won't trigger failure alerts or clutter your error reports. The diagnostic focuses error alerts on actual Windows system, security, and driver updates that require attention.

#### Run All Checks
```cmd
WinUpdateDiag.exe --all
```
Performs comprehensive diagnostics and reporting:
- **Configuration Display**: Windows Update settings, WSUS, MDM policies
- **Diagnostics**: All diagnostic checks including services, disk space, connectivity, and pending reboots
- **Update History**: Last 5 non-Defender updates and last 5 Defender updates (shown separately)

This is ideal for getting a complete overview of the system's Windows Update status without listing potentially lengthy available/pending/applicable update lists.

#### Verbose Output
```cmd
WinUpdateDiag.exe --list --verbose
```
Shows additional details including full descriptions and support URLs.

#### Run All Checks with Logging
```cmd
WinUpdateDiag.exe --logall
```
Runs comprehensive diagnostics (same as `--all`) and logs the complete output to file(s):
- **Configuration Display**: Windows Update settings, WSUS, MDM policies
- **Diagnostics**: All diagnostic checks including:
  - Service status checks
  - Disk space validation
  - Pending reboot detection
  - Update database health
  - **Last Windows Update scan status** (success/failure with error codes)
  - Network connectivity
  - System integrity
  - Feature update restrictions
  - MDM policy detection
- **Update History**: Last 5 non-Defender updates and last 5 Defender updates (shown separately)

Log files will be created in:
- `C:\ProgramData\Microsoft\IntuneManagementExtension\Logs\WinUdateDiag.log` (if directory exists)

#### Store Diagnostics in Registry

```cmd
WinUpdateDiag.exe --store-registry
```

`--store-registry` automatically runs the diagnostic suite. The equivalent explicit form is `--diagnose --store-registry`. The paused update check is included and stored with the other diagnostic results.

Runs diagnostics and stores the results in the Windows registry at:
```
HKEY_LOCAL_MACHINE\SOFTWARE\WinUpdateDiag
```

**Requirements:**
- Must run as administrator (UAC elevation required)
- Registry key is automatically cleared before writing to ensure fresh data
- Results are organized by status:
  - `Pass_0000`, `Pass_0001`, etc. - Passing diagnostic checks
  - `Warning_0000`, `Warning_0001`, etc. - Warnings detected
  - `Error_0000`, `Error_0001`, etc. - Errors detected
- Summary statistics are stored separately (total count, passed, warnings, errors)

**Typical Usage:**
- Use with Windows Remote Management (WinRM) or Group Policy scripts for centralized monitoring
- Enables remote diagnostic collection from managed Windows systems
- Allows third-party monitoring tools to query diagnostic results via registry

**Example - Remote Collection:**
```powershell
# Run remotely via WinRM
Invoke-Command -ComputerName RemotePC -ScriptBlock {
    & "C:\Program Files\WinUpdateDiag\WinUpdateDiag.exe" --store-registry
}

# Read results from registry
$results = Get-ItemProperty -Path "HKLM:\SOFTWARE\WinUpdateDiag"
```

**Important:** Logs are written to **BOTH** locations simultaneously when both are available.

This is particularly useful for:
- **Enterprise environments**: Intune/MDM managed devices with centralized log collection
- **Remote troubleshooting**: Capturing complete diagnostic output for later analysis
- **Automated scripts**: Running diagnostics via scheduled tasks or deployment scripts
- **Documentation**: Creating a record of the system's update status at a specific point in time
- **Redundancy**: Multiple log locations ensure logs are preserved even if one location is unavailable

**Notes:** 
- Output is written to the console and all log files simultaneously
- Log files are overwritten on each run (previous logs are not preserved)
- To view full update lists, use individual options: `--list`, `--pending`, or `--applicable`

## Diagnostic Checks

The diagnostic feature checks:

1. **Windows Update Service (wuauserv)**: Ensures the core update service is running
2. **BITS Service**: Verifies Background Intelligent Transfer Service is operational
3. **Cryptographic Services**: Checks if crypto services required for update verification are running
4. **Windows Installer Service**: Validates installer service availability
5. **Disk Space**: Warns if free space is below 20GB, errors if below 10GB
6. **Pending Reboot**: Detects if a restart is required to complete previous updates
7. **Update Database**: Checks for database corruption or excessive size
8. **Network Connectivity**: Tests HTTP connection to Microsoft servers (uses `msftconnecttest.com` - the same endpoint Windows uses)
9. **System Integrity**: Verifies critical Windows Update paths exist
10. **Feature Update Restrictions**: Detects settings that block or limit feature update installation
11. **Update Pause Status**: Detects active feature and quality update pauses from the Windows Update UI or MDM policy

### Network Connectivity Check Details
- **Primary test**: HTTP request to `http://www.msftconnecttest.com/connecttest.txt`
- **Fallback test**: Ping to `8.8.8.8` to verify basic internet connectivity
- **Respects proxy settings**: Uses system proxy configuration and credentials
- **Result interpretation**:
  - ✓ **Pass**: Can reach Microsoft servers
  - ⚠️ **Warning**: Internet works but Microsoft servers unreachable (firewall/proxy issue)
  - ✗ **Error**: No network connectivity detected

### Feature Update Restrictions Check
Detects the following restrictions:
- **Feature update deferrals**: Days to defer feature updates
- **Paused feature updates**: Whether feature updates are currently paused
- **Target release version**: If updates are limited to a specific Windows version
- **Product version restrictions**: Restrictions on Windows product version
- **OS upgrade disabled**: Complete block on OS upgrades
- **Windows Update for Business**: Deferral and pause settings

**Registry Keys Checked:**
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate`
  - DeferFeatureUpdates, DeferFeatureUpdatesPeriodInDays
  - PauseFeatureUpdates
  - TargetReleaseVersion, TargetReleaseVersionInfo
  - ProductVersion
  - DisableOSUpgrade
- `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`
  - PauseFeatureUpdatesStartTime, PauseFeatureUpdatesEndTime
  - PauseQualityUpdatesStartTime, PauseQualityUpdatesEndTime
  - DeferFeatureUpdatesPeriodInDays

### Update Pause Status Check

This check reports an **Error** whenever feature or quality updates are actively paused:

- **Windows Update UI pauses**: Checks `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings` for feature and quality pause values and active pause end times.
- **MDM/Intune pauses**: Checks `HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Update` for:
  - `PauseFeatureUpdates`
  - `PauseQualityUpdates`
- **Registry storage**: With `--store-registry`, the result is stored under `HKEY_LOCAL_MACHINE\SOFTWARE\WinUpdateDiag` as `Error_####` when paused or `Pass_####` when no pause is detected.

An active pause prevents normal update processing and should be resolved before updates are expected to install.

### MDM Policy Check (Configuration Output)
Reports MDM-managed Windows Update settings including:
- **MDM Enrollment Status**: Shows if device is enrolled with an MDM provider (Intune, SCCM/ConfigMgr, or another provider)
- **Intune Management Extension**: Reported only when an active Intune enrollment is present, so stale OMADM or SCCM keys are not treated as Intune management
- **Update Policies**: All MDM-controlled update policies from `PolicyManager\current\device\Update`
- **Active Hours**: MDM-configured active hours for update installation
- **Branch Readiness Level**: Semi-Annual Channel configuration
- **Update Service URL**: Custom update server URLs configured via MDM

**Registry Keys Checked:**
- `HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Update`
- `HKLM\SOFTWARE\Microsoft\Enrollments`
- `HKLM\SOFTWARE\Microsoft\IntuneManagementExtension\Win32Apps` (used only after an active Intune enrollment is confirmed)

**Detection rules:**
- Active MDM providers such as Intune, SCCM/ConfigMgr, and local/cloud authority enrollments are reported from `Enrollments`.
- Intune Management Extension presence is not sufficient by itself.
- Stale OMADM account keys or SCCM/ConfigMgr provider records do not count as Intune management.

**Useful for:**
- Corporate/managed devices to see what policies are in effect
- Troubleshooting why updates aren't installing
- Understanding organizational update policies

## Configuration Information

The configuration display shows:

- Auto Update enabled/disabled status
- Auto Update behavior (notify, download, install automatically)
- WSUS server settings (if configured)
- Target group membership
- Scheduled installation day and time
- Service status for all update-related services
- Last successful download and search times
- **Registry keys checked**: All registry keys examined with their existence status and values
  - `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` - Policy settings
  - `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU` - Auto Update policies
  - `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update` - Auto Update settings
  - `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\Results\Download` - Download results
  - `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\Results\Search` - Search results
  - `HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Update` - MDM update policies
  - `HKLM\SOFTWARE\Microsoft\Enrollments` - MDM enrollment information

**Note:** All registry access uses the 64-bit registry view to avoid WOW6432Node redirection, ensuring accurate policy detection on 64-bit systems.

## Update Information Displayed

For each update, the tool shows:

- Title
- KB article numbers
- Download status
- Mandatory/optional classification
- Download size
- Reboot requirement (determined from InstallationBehavior.RebootBehavior)
- Severity level
- Update categories

### Understanding Update States

The tool provides three different views of updates:

1. **Available Updates** (`--list`): Shows updates that Windows Update has found and made available to your system
2. **Pending Updates** (`--pending`): Shows updates that have been downloaded but are waiting to be installed
3. **Applicable Updates** (`--applicable`): Shows ALL updates that are not yet installed, regardless of download status
   - This is the most comprehensive view
   - Includes both downloaded and not-yet-downloaded updates
   - Shows a summary: "X downloaded, Y not downloaded"
   - Useful for getting a complete picture of what updates your system needs

### Technical Notes
- **Reboot detection**: Uses `InstallationBehavior.RebootBehavior` to determine if reboot is required
- **Error handling**: Provides specific messages for common COM errors (0x80240032, 0x80240002, 0x80240437)
- **Fallback search**: If advanced search criteria fail, falls back to simpler criteria
- **Registry access**: All registry operations use 64-bit registry view (`RegistryView.Registry64`) to avoid WOW6432Node redirection on 64-bit systems

## Exit Codes

- `0`: Success
- Non-zero: Error occurred (check console output)

## Administrator Privileges

While the tool can run without administrator privileges, some features may be limited:

- Service status checks may fail
- Some registry keys may be inaccessible
- WMI queries might be restricted

It's recommended to run the tool as administrator for full functionality.

## Troubleshooting

### "Access Denied" Errors
Run the tool as administrator.

### "COM object creation failed"
Ensure Windows Update Agent API is properly registered:
```cmd
regsvr32 wuapi.dll
```

### Error 0x80240032 (WU_E_INVALID_CRITERIA)
This error indicates invalid search criteria or Windows Update service issues:
- **Restart Windows Update service**: `net stop wuauserv && net start wuauserv`
- **Check if system restart is needed**: Run `WinUpdateDiag.exe --diagnose`
- The tool now provides detailed guidance when this error occurs

### Network Connectivity Failures
The tool uses HTTP requests to `msftconnecttest.com` instead of ping:
- If this fails, it tests general internet connectivity
- Check firewall settings if Microsoft servers are unreachable
- Verify proxy configuration if in a corporate environment

### Feature Updates Not Installing
Run diagnostics to check for blocks:
```cmd
WinUpdateDiag.exe --diagnose
```
Look for the "Feature Update Restrictions" section which will show:
- Feature update deferrals
- Paused updates
- Version targeting restrictions
- OS upgrade blocks

### MDM/Intune Managed Devices
If your device is managed by Intune or another MDM, display its configuration:
```cmd
WinUpdateDiag.exe --config
```
Check the "MDM/Intune Policies" section to see:
- What update policies are enforced
- Active hours configuration
- Branch readiness settings

### Update History Shows Fewer Entries Than Requested
If you request 20 update history entries but receive fewer, it may be due to:

1. **Duplicate entries of the same update** - The tool automatically deduplicates history to show each unique update only once
2. **Filtered noisy packages** - Microsoft Store packages like `Microsoft.WindowsAppRuntime.2` are automatically filtered out to focus on actual system updates
3. **Actual history size** - The system may have fewer than the requested number of updates in history

To see the full unfiltered count, note that the tool searches and deduplicates a much larger pool (50x the requested count) to ensure you get the requested number of actual updates.
- Custom update server URLs

### No Updates Found
- Check network connectivity
- Verify Windows Update service is running
- Check if updates are being managed by WSUS
- Run diagnostics to identify issues

### Service Check Failures
Restart the required services:
```cmd
net start wuauserv
net start BITS
net start cryptsvc
```

### Driver Updates Not Showing in --applicable
If driver updates aren't appearing in `--applicable` results, they may be blocked by MDM policy:
```cmd
WinUpdateDiag.exe --drivers
```
This will:
- Check if the `ExcludeWUDriversInQualityUpdate` MDM policy is active
- Attempt to enumerate driver updates that are being blocked
- Provide guidance if drivers cannot be enumerated due to API-level enforcement

**Common Causes:**
- Enterprise MDM policies (Intune, Autopatch, WSUS)
- Group Policy settings that exclude driver updates
- IT departments often exclude drivers to control deployment separately

**Solutions:**
- Contact your IT administrator to request driver installation
- Check Device Manager for devices with available updates
- Temporarily disable the policy (requires admin/MDM access)

## Similar PowerShell Functionality

This tool provides similar functionality to PSWindowsUpdate cmdlets:

| PSWindowsUpdate | WinUpdateDiag |
|----------------|---------------|
| Get-WindowsUpdate | --list or --applicable |
| Get-WUSettings | --config |
| Get-WUHistory | --history, --history-defender, --history-exclude-defender |
| - | --diagnose |
| - | --pending |
| - | --drivers |
| - | --logall |

**Notes**: 
- The `--applicable` option is most similar to PSWindowsUpdate's `Get-WindowsUpdate` behavior, showing all updates that can be installed.
- The history filtering options (`--history-defender`, `--history-exclude-defender`) provide more granular control than PSWindowsUpdate for filtering Defender definition updates.
- The `--logall` option provides automatic file logging to enterprise log directories (Intune/custom deployment folders), making it ideal for remote troubleshooting and automated monitoring.

## License

This is a diagnostic utility tool. Use at your own risk.

## Contributing

To extend functionality:
1. Add new diagnostic checks in `WindowsUpdateDiagnostics.cs`
2. Add new configuration options in `WindowsUpdateConfiguration.cs`
3. Extend command-line options in `CommandLineOptions.cs`
4. Add new update operations in `WindowsUpdateManager.cs`
