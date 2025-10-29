# mojoPortal Deployment Procedures for Windows VM

## Document Purpose
This document provides step-by-step commands and procedures for deploying mojoPortal from source code to a Windows Server VM with IIS and Azure SQL Database.

**Target Audience:** DevOps engineers, system administrators
**Environment:** Windows Server 2019/2022 on Azure VM
**Database:** Azure SQL Database
**Prerequisites Time:** ~30 minutes
**Deployment Time:** ~20 minutes

---

## Pre-Deployment Checklist

### Required Information
Before starting, gather the following information:

- [ ] Azure VM Public IP Address: `________________`
- [ ] Azure SQL Server Name: `________________.database.windows.net`
- [ ] Azure SQL Database Name: `________________`
- [ ] SQL Admin Username: `________________`
- [ ] SQL Admin Password: `________________`
- [ ] GitHub Repository URL: `https://github.com/i7MEDIA/mojoportal.git`

### Required Access
- [ ] RDP access to Windows VM
- [ ] Azure Portal access for SQL Database configuration
- [ ] Internet connectivity on VM (for downloading packages)

---

## Phase 0: Initial VM Setup

**Estimated Time:** 15 minutes

### Step 0.1: Connect to VM

```powershell
# From your local machine, download RDP file from Azure Portal
# Or create RDP connection to your VM's public IP
# Connect via Remote Desktop
```

### Step 0.2: Update Windows (Optional but Recommended)

```powershell
# Open PowerShell as Administrator
# Check for updates
Start-Process ms-settings:windowsupdate
```

### Step 0.3: Verify .NET Framework 4.8.1 Runtime

```powershell
# Check installed .NET Framework version
$key = 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full'
(Get-ItemProperty $key -ErrorAction SilentlyContinue).Release

# Output should be >= 528449 for .NET 4.8.1
# If not, download and install from:
# https://dotnet.microsoft.com/download/dotnet-framework/net481
```

**Expected Output:**
```
528449  # or higher = .NET 4.8.1 is installed
```

---

## Phase 1: Install Prerequisites

**Estimated Time:** 15 minutes

### Step 1.1: Install IIS with ASP.NET Support

```powershell
# Open PowerShell as Administrator
# Install IIS and required features
Install-WindowsFeature -name Web-Server -IncludeManagementTools
Install-WindowsFeature Web-Asp-Net45
Install-WindowsFeature Web-Net-Ext45
Install-WindowsFeature Web-ISAPI-Ext
Install-WindowsFeature Web-ISAPI-Filter
Install-WindowsFeature Web-Mgmt-Console

# Verify IIS installation
iisreset
```

**Verification:**
```powershell
# Open browser and navigate to http://localhost
# You should see IIS default page
```

### Step 1.2: Install Visual Studio Build Tools

**Option A: Download and Install via GUI**
1. Download Visual Studio 2022 Community from: https://visualstudio.microsoft.com/downloads/
2. Run installer
3. Select "ASP.NET and web development" workload
4. Click Install
5. Wait for installation to complete (~10 minutes)

**Option B: Using Chocolatey (if available)**
```powershell
# Install Chocolatey first if not installed
Set-ExecutionPolicy Bypass -Scope Process -Force
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072
iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))

# Install Visual Studio Build Tools
choco install visualstudio2022community --package-parameters "--add Microsoft.VisualStudio.Workload.NetWeb" -y
```

### Step 1.3: Install .NET Framework 4.8.1 Developer Pack

```powershell
# Download Developer Pack
$url = "https://go.microsoft.com/fwlink/?linkid=2203306"
$output = "$env:TEMP\ndp481-devpack-enu.exe"
Invoke-WebRequest -Uri $url -OutFile $output

# Install silently
Start-Process -FilePath $output -Args "/quiet /norestart" -Wait

# Verify installation
$key = 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full'
Get-ItemProperty $key | Select-Object Release, Version
```

**Expected Output:**
```
Release : 528449
Version : 4.8.09037
```

### Step 1.4: Create Working Directory

```powershell
# Create directory for source code
New-Item -Path "C:\Deploy" -ItemType Directory -Force
Set-Location C:\Deploy
```

---

## Phase 2: Clone Source Code from GitHub

**Estimated Time:** 3 minutes

### Step 2.1: Install Git (if not installed)

```powershell
# Check if git is installed
git --version

# If not installed, download from: https://git-scm.com/download/win
# Or use Chocolatey:
choco install git -y

# Restart PowerShell after installation
```

### Step 2.2: Clone mojoPortal Repository

```powershell
# Navigate to deploy directory
Set-Location C:\Deploy

# Clone repository
git clone https://github.com/i7MEDIA/mojoportal.git

# Navigate into repository
Set-Location C:\Deploy\mojoportal
```

**Verification:**
```powershell
# List files in repository
Get-ChildItem

# You should see: Web, mojoPortal.Business, mojoPortal.Core, etc.
```

---

## Phase 3: Restore NuGet Packages

**Estimated Time:** 5 minutes

### Step 3.1: Download NuGet.exe

```powershell
# Ensure you're in the mojoportal directory
Set-Location C:\Deploy\mojoportal

# Download nuget.exe
Invoke-WebRequest -Uri "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe" -OutFile "nuget.exe"

# Verify download
Get-Item nuget.exe
```

### Step 3.2: Restore Packages

```powershell
# Restore all NuGet packages for the solution
.\nuget.exe restore mojoportal.sln

# This will take 3-5 minutes
# Watch for "Restore completed" message
```

**Expected Output:**
```
Restoring NuGet packages...
To prevent NuGet from downloading packages during build, open the Visual Studio Options...
Feeds used:
  https://api.nuget.org/v3/index.json
...
Restore completed in 45.23 sec.
```

**Troubleshooting:**
```powershell
# If restore fails with SSL/TLS error:
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Then retry restore
.\nuget.exe restore mojoportal.sln
```

---

## Phase 4: Build the Solution

**Estimated Time:** 5 minutes

### Step 4.1: Open Developer Command Prompt

```powershell
# Close current PowerShell window
# From Start Menu, open:
# "Developer Command Prompt for VS 2022" or "Developer PowerShell for VS 2022"

# Navigate to repository
cd C:\Deploy\mojoportal
```

### Step 4.2: Verify MSBuild is Available

```powershell
# Check msbuild version
msbuild -version
```

**Expected Output:**
```
MSBuild version 17.x.x.x for .NET Framework
```

**Troubleshooting:**
If msbuild is not found:
```powershell
# Find msbuild path
Get-ChildItem "C:\Program Files\Microsoft Visual Studio" -Recurse -Filter msbuild.exe -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName

# Use full path or add to PATH environment variable
```

### Step 4.3: Build the Solution

```powershell
# Build in Release configuration for production
msbuild mojoportal.sln -p:Configuration=Release -p:Platform="Any CPU"

# Build process will take 3-5 minutes
# Watch for "Build succeeded" message
```

**Expected Output:**
```
Build started...
...
Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:03:45.23
```

**Troubleshooting Common Build Errors:**

**Error: "Circular dependency"**
```powershell
# Solution: Use Visual Studio GUI instead
devenv mojoportal.sln /build Release
```

**Error: "Missing NuGet targets"**
```powershell
# Re-restore packages
.\nuget.exe restore mojoportal.sln -Force

# Then rebuild
msbuild mojoportal.sln -p:Configuration=Release -t:rebuild
```

### Step 4.4: Verify Build Output

```powershell
# Check if bin folder was created with DLLs
Test-Path C:\Deploy\mojoportal\Web\bin

# List key DLLs
Get-ChildItem C:\Users\synthesis-joey\Workspace\mojoportal-v02\Web\bin\*.dll | Select-Object Name, Length, LastWriteTime | Format-Table
```

**Expected Files:**
- mojoPortal.Web.dll
- mojoPortal.Business.dll
- mojoPortal.Core.dll
- mojoPortal.Data.MSSQL.dll
- Newtonsoft.Json.dll
- (Many other DLLs)

---

## Phase 5: Deploy to IIS

**Estimated Time:** 5 minutes

### Step 5.1: Create IIS Directory

```powershell
# Create deployment directory
New-Item -Path "C:\inetpub\wwwroot\mojoportal-v02" -ItemType Directory -Force

# Verify creation
Test-Path C:\inetpub\wwwroot\mojoportal
```

### Step 5.2: Copy Files to IIS Directory

```powershell
# Copy all files from Web directory to IIS
Copy-Item -Path "C:\Users\synthesis-joey\Workspace\mojoportal-v02\Web\*" -Destination "C:\inetpub\wwwroot\mojoportal" -Recurse -Force

# This will take 2-3 minutes depending on file size
# Watch for completion
```

**Verification:**
```powershell
# Verify key files were copied
Test-Path C:\inetpub\wwwroot\mojoportal\Web.config
Test-Path C:\inetpub\wwwroot\mojoportal\bin\mojoPortal.Web.dll
Test-Path C:\inetpub\wwwroot\mojoportal\Setup\Default.aspx

# Count total files
(Get-ChildItem C:\inetpub\wwwroot\mojoportal -Recurse -File).Count
# Should be several thousand files
```

### Step 5.3: Set File Permissions

```powershell
# Grant IIS_IUSRS full control
icacls "C:\inetpub\wwwroot\mojoportal" /grant "IIS_IUSRS:(OI)(CI)F" /T

# This will take 1-2 minutes for all files
```

**Expected Output:**
```
processed file: C:\inetpub\wwwroot\mojoportal\Web.config
processed file: C:\inetpub\wwwroot\mojoportal\Default.aspx
...
Successfully processed XXXX files
```

---

## Phase 6: Configure IIS

**Estimated Time:** 5 minutes

### Step 6.1: Create Application Pool via PowerShell

```powershell
# Import IIS module
Import-Module WebAdministration

# Create application pool
New-WebAppPool -Name "mojoPortalAppPool"

# Configure .NET version
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name managedRuntimeVersion -Value "v4.0"

# Set identity (default: ApplicationPoolIdentity)
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name processModel.identityType -Value "ApplicationPoolIdentity"

# Verify creation
Get-WebAppPoolState -Name "mojoPortalAppPool"
```

**If PowerShell IIS commands fail, use IIS Manager GUI:**

### Step 6.2: Create Application Pool via IIS Manager (Alternative)

1. Press `Win + R`, type `inetmgr`, press Enter
2. Expand server name in left panel
3. Right-click "Application Pools" → "Add Application Pool"
   - Name: `mojoPortalAppPool`
   - .NET CLR version: `.NET CLR Version v4.0.30319`
   - Managed pipeline mode: `Integrated`
   - Click OK

### Step 6.3: Stop Default Web Site

```powershell
# Stop Default Web Site to free port 80
Stop-Website -Name "Default Web Site"
```

**Or via IIS Manager:**
1. In IIS Manager, click "Default Web Site"
2. Click "Stop" in right panel

### Step 6.4: Create Website via PowerShell

```powershell
# Create new website
New-Website -Name "mojoPortal" `
            -Port 80 `
            -PhysicalPath "C:\inetpub\wwwroot\mojoportal" `
            -ApplicationPool "mojoPortalAppPool" `
            -Force

# Start the website
Start-Website -Name "mojoPortal"

# Verify site is running
Get-Website -Name "mojoPortal"
```

**Expected Output:**
```
Name          ID   State      Physical Path                          Bindings
----          --   -----      -------------                          --------
mojoPortal    2    Started    C:\inetpub\wwwroot\mojoportal         http *:80:
```

### Step 6.5: Create Website via IIS Manager (Alternative)

1. In IIS Manager, right-click "Sites" → "Add Website"
2. Fill in:
   - Site name: `mojoPortal`
   - Application pool: `mojoPortalAppPool`
   - Physical path: `C:\inetpub\wwwroot\mojoportal`
   - Binding: Type=http, IP=All Unassigned, Port=80
3. Click OK
4. Ensure site shows "Started" in right panel

### Step 6.6: Configure Windows Firewall

```powershell
# Allow HTTP traffic (port 80)
New-NetFirewallRule -DisplayName "Allow HTTP" -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow

# Allow HTTPS traffic (port 443) - for future SSL setup
New-NetFirewallRule -DisplayName "Allow HTTPS" -Direction Inbound -Protocol TCP -LocalPort 443 -Action Allow
```

### Step 6.7: Verify IIS Configuration

```powershell
# Test IIS is serving files
# Get VM's public IP
$publicIP = (Invoke-WebRequest -Uri "https://api.ipify.org").Content
Write-Host "Your VM Public IP: $publicIP"
Write-Host "Test URL: http://$publicIP"

# Try to access from browser on your local machine
Start-Process "http://$publicIP"
```

---

## Phase 7: Configure Azure SQL Database

**Estimated Time:** 5 minutes

### Step 7.1: Create Azure SQL Database (If Not Already Created)

**Via Azure Portal:**
1. Go to https://portal.azure.com
2. Click "+ Create a resource"
3. Search "SQL Database" → Create
4. Fill in:
   - Resource group: Create new or select existing
   - Database name: `mojoportal-db`
   - Server: Create new
     - Server name: `mojoportal-sql-[unique]`
     - Location: Same as VM
     - Authentication: SQL authentication
     - Login: `mojoadmin`
     - Password: [Strong password]
   - Compute + storage: Basic or Standard S0
5. Click Review + Create → Create
6. Wait for deployment (2-3 minutes)

### Step 7.2: Configure SQL Server Firewall

**Get VM's Public IP:**
```powershell
# On the VM, get public IP
$vmPublicIP = (Invoke-WebRequest -Uri "https://api.ipify.org").Content
Write-Host "VM Public IP: $vmPublicIP"
# Copy this IP address
```

**Configure Firewall via Azure Portal:**
1. Go to SQL Server (not database)
2. Click "Networking" in left menu
3. Under "Firewall rules":
   - Click "Add your client IP" (if accessing from your machine)
   - Click "+ Add a firewall rule"
     - Rule name: `AllowVM`
     - Start IP: [Paste VM public IP]
     - End IP: [Same VM public IP]
4. Toggle "Allow Azure services and resources to access this server" to ON
5. Click "Save"

### Step 7.3: Get Connection String

**Via Azure Portal:**
1. Go to SQL Database (mojoportal-db)
2. Click "Connection strings" in left menu
3. Copy "ADO.NET (SQL authentication)" connection string
4. Replace `{your_password}` with actual password

**Connection String Format:**
```
Server=tcp:mojoportal-sql-[unique].database.windows.net,1433;Initial Catalog=mojoportal-db;Persist Security Info=False;User ID=mojoadmin;Password=YourPassword;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

### Step 7.4: Test Connection from VM

```powershell
# Test network connectivity
Test-NetConnection -ComputerName "mojoportal-sql-[unique].database.windows.net" -Port 1433

# Expected output:
# TcpTestSucceeded : True
```

**If TcpTestSucceeded is False:**
- Verify firewall rules in Azure Portal
- Check that VM public IP is correct
- Ensure SQL Server allows Azure services

---

## Phase 8: Configure Database Connection

**Estimated Time:** 3 minutes

### Step 8.1: Create user.config File

```powershell
# Navigate to IIS directory
Set-Location C:\inetpub\wwwroot\mojoportal

# Check if user.config.sample exists
Test-Path .\user.config.sample

# Copy sample to user.config
Copy-Item .\user.config.sample .\user.config -Force

# Verify creation
Test-Path .\user.config
```

### Step 8.2: Edit user.config with Connection String

```powershell
# Open user.config in notepad
notepad C:\inetpub\wwwroot\mojoportal\user.config
```

**In Notepad:**
1. Find the line containing `<add key="MSSQLConnectionString"`
2. Replace the entire `value="..."` with your connection string
3. Ensure no line breaks within the value attribute

**Example:**
```xml
<add key="MSSQLConnectionString" value="Server=tcp:mojoportal-sql-unique.database.windows.net,1433;Initial Catalog=mojoportal-db;Persist Security Info=False;User ID=mojoadmin;Password=YourStrongPassword123!;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" />
```

**Important Notes:**
- Password must match exactly what you set in Azure
- No spaces before or after the connection string
- If password contains special XML characters, escape them:
  - `&` → `&amp;`
  - `<` → `&lt;`
  - `>` → `&gt;`
  - `"` → `&quot;`
  - `'` → `&apos;`

4. Save file (Ctrl+S)
5. Close Notepad

### Step 8.3: Verify user.config Syntax

```powershell
# Read user.config to verify
Get-Content C:\inetpub\wwwroot\mojoportal\user.config | Select-String "MSSQLConnectionString"

# Should show your connection string (password will be visible, be careful)
```

### Step 8.4: Restart IIS

```powershell
# Restart IIS to load new configuration
iisreset

# Wait for restart to complete
Start-Sleep -Seconds 5

# Verify mojoPortal site is running
Get-Website -Name "mojoPortal" | Select-Object Name, State
```

**Expected Output:**
```
Name       State
----       -----
mojoPortal Started
```

---

## Phase 9: Run Database Setup

**Estimated Time:** 5-10 minutes

### Step 9.1: Access Setup Page

```powershell
# Get VM public IP
$publicIP = (Invoke-WebRequest -Uri "https://api.ipify.org").Content
$setupUrl = "http://$publicIP/Setup/Default.aspx"
Write-Host "Setup URL: $setupUrl"
Write-Host "Opening browser..."

# Open browser (on VM or copy URL to your local machine)
Start-Process $setupUrl
```

### Step 9.2: Monitor Setup Progress

**Expected Setup Screens:**

**Screen 1: Initial Check**
- File system permissions ok ✓
- MSSQL database connection ok ✓
- Database permissions are sufficient to alter schema ✓
- Database initial schema needs to be created ⚠

**Screen 2: Installing Core Schema**
- Installing mojoportal-core - v2.x.x.x
- Wait 3-5 minutes

**Screen 3: Installing Feature Schemas**
- Installing various feature modules
- Wait 2-3 minutes

**Screen 4: Setup Complete**
- Default admin credentials displayed
- Link to home page

### Step 9.3: Troubleshooting Setup Errors

**Error: "Cannot connect to the MSSQL database"**

Solution:
```powershell
# Verify connection string
notepad C:\inetpub\wwwroot\mojoportal\user.config

# Test connection manually
Test-NetConnection -ComputerName "your-server.database.windows.net" -Port 1433

# Check Azure SQL firewall rules
# Ensure VM public IP is allowed

# Restart IIS after fixing
iisreset
```

**Error: "Login failed for user 'mojoadmin'"**

Solution:
```powershell
# Password is incorrect or has special characters
# Re-check password in Azure Portal
# Reset SQL admin password if needed:
# Azure Portal → SQL Server → Reset password

# Update user.config with correct password
notepad C:\inetpub\wwwroot\mojoportal\user.config

# Restart IIS
iisreset
```

**Error: "Setup is already in progress"**

Solution:
```powershell
# Wait 5 minutes and refresh the page
# If still showing, reset IIS
iisreset
Start-Sleep -Seconds 10

# Then refresh browser
```

### Step 9.4: Save Admin Credentials

**IMPORTANT:** When setup completes, save these credentials:

```
Username: admin
Email: admin@admin.com (or as shown)
Password: [Generated password shown on screen]
```

**Write them down immediately or take a screenshot!**

---

## Phase 10: Verify Deployment

**Estimated Time:** 5 minutes

### Step 10.1: Access Home Page

```powershell
# Get site URL
$publicIP = (Invoke-WebRequest -Uri "https://api.ipify.org").Content
Write-Host "Site URL: http://$publicIP"

# Open browser
Start-Process "http://$publicIP"
```

### Step 10.2: Login as Administrator

1. Click "Login" or "Sign In" link
2. Enter admin credentials from setup
3. Click "Login"
4. You should see admin menu

### Step 10.3: Change Admin Password

1. After logging in, go to User Profile or Account Settings
2. Change password to something secure
3. Save new password in secure location

### Step 10.4: Verify Database Connection

```powershell
# Check Azure SQL Database activity
# Go to Azure Portal → SQL Database → Query Performance Insight
# Should see queries being executed
```

### Step 10.5: Test Basic Functionality

**Create a Test Page:**
1. Login as admin
2. Go to Administration → Content Manager or Pages
3. Try creating a new page
4. Add some content
5. Save and view

**Expected Result:** Page is created and displayed successfully

### Step 10.6: Check IIS Logs

```powershell
# View recent IIS logs
$logPath = "C:\inetpub\logs\LogFiles\W3SVC*"
Get-ChildItem $logPath -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | Get-Content -Tail 20
```

**Look for:** Status codes (200, 304 are good; 500, 404 are errors)

---

## Phase 11: Post-Deployment Configuration

**Estimated Time:** 10 minutes

### Step 11.1: Disable Setup Page

```powershell
# Edit Web.config
notepad C:\inetpub\wwwroot\mojoportal\Web.config
```

**In Web.config, find `<appSettings>` and add:**
```xml
<add key="DisableSetup" value="true" />
```

Save and close.

### Step 11.2: Disable Debug Mode

**In same Web.config, find:**
```xml
<compilation debug="true" targetFramework="4.8.1" />
```

**Change to:**
```xml
<compilation debug="false" targetFramework="4.8.1" />
```

Save and close.

### Step 11.3: Configure Custom Errors

**In Web.config, find:**
```xml
<customErrors mode="Off" />
```

**Change to:**
```xml
<customErrors mode="On" defaultRedirect="~/Error.aspx" />
```

Save and close.

### Step 11.4: Restart IIS to Apply Changes

```powershell
iisreset
```

### Step 11.5: Configure Automated Backups

**Azure SQL Database Backup (Automatic):**
- Azure SQL automatically backs up databases
- Verify in Azure Portal → SQL Database → Backups
- Configure retention period as needed

**File System Backup:**
```powershell
# Option 1: Use Azure Backup for VM
# Configure in Azure Portal → VM → Backup

# Option 2: Manual backup script
$backupPath = "D:\Backups\mojoPortal-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
New-Item -Path $backupPath -ItemType Directory -Force
Copy-Item -Path "C:\inetpub\wwwroot\mojoportal\Data" -Destination $backupPath -Recurse -Force
```

### Step 11.6: Configure Monitoring

**Enable IIS Detailed Errors:**
1. Open IIS Manager
2. Select mojoPortal site
3. Double-click "Error Pages"
4. Click "Edit Feature Settings" in right panel
5. Select "Detailed errors"
6. Click OK

**Windows Event Viewer:**
```powershell
# View application errors
Get-EventLog -LogName Application -Newest 20 -EntryType Error | Format-Table TimeGenerated, Source, Message -Wrap
```

### Step 11.7: Configure SSL/HTTPS (Recommended for Production)

**Option A: Free SSL with Let's Encrypt**
1. Install Win-ACME (WACS): https://www.win-acme.com/
2. Follow wizard to generate certificate
3. Auto-configures IIS

**Option B: Upload Your Own Certificate**
1. In IIS Manager, click server name
2. Double-click "Server Certificates"
3. Import certificate
4. Edit mojoPortal site bindings
5. Add HTTPS binding with certificate

---

## Phase 12: Performance Tuning

**Estimated Time:** 10 minutes (optional)

### Step 12.1: Configure Application Pool Settings

```powershell
# Set recycling times (2 AM daily)
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name recycling.periodicRestart.time -Value "02:00:00"

# Set idle timeout (20 minutes)
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name processModel.idleTimeout -Value "00:20:00"

# Set queue length
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name queueLength -Value 1000
```

### Step 12.2: Enable Output Caching

1. In IIS Manager, select mojoPortal site
2. Double-click "Output Caching"
3. Click "Add..." in right panel
4. File extension: `.aspx`
5. Check "User-mode caching"
6. Check "Monitor file dependencies"
7. Click OK

### Step 12.3: Configure Compression

```powershell
# Enable static and dynamic compression
Set-WebConfigurationProperty -Filter "/system.webServer/urlCompression" -PSPath "IIS:\Sites\mojoPortal" -Name "doStaticCompression" -Value $true
Set-WebConfigurationProperty -Filter "/system.webServer/urlCompression" -PSPath "IIS:\Sites\mojoPortal" -Name "doDynamicCompression" -Value $true
```

### Step 12.4: Configure Azure SQL Performance Tier

**If experiencing slow performance:**
1. Go to Azure Portal → SQL Database
2. Click "Compute + storage"
3. Upgrade to higher tier (S1, S2, or Standard)
4. Click Apply

---

## Deployment Verification Checklist

### Functional Tests
- [ ] Home page loads successfully
- [ ] Admin login works
- [ ] Can create a new page
- [ ] Can add content to page
- [ ] Can upload an image
- [ ] Can create a new user
- [ ] Email functionality works (if configured)

### Security Tests
- [ ] Setup page is disabled (`DisableSetup=true`)
- [ ] Debug mode is off (`debug="false"`)
- [ ] Custom errors are enabled
- [ ] Admin password has been changed
- [ ] SQL connection uses least privilege account (not admin)
- [ ] HTTPS is configured (production only)

### Performance Tests
- [ ] Page load time < 3 seconds
- [ ] Database queries are fast
- [ ] No error messages in Event Viewer
- [ ] IIS logs show 200/304 status codes

### Backup Tests
- [ ] Azure SQL backup is configured
- [ ] File system backup is configured
- [ ] Backup restoration process is documented

---

## Troubleshooting Guide

### Site Not Loading

**Symptom:** Browser shows "Can't reach this page"

**Solutions:**
```powershell
# Check if site is running
Get-Website -Name "mojoPortal"

# If stopped, start it
Start-Website -Name "mojoPortal"

# Check Windows Firewall
Get-NetFirewallRule -DisplayName "Allow HTTP" | Select-Object DisplayName, Enabled

# Check Azure NSG (Network Security Group)
# Ensure inbound rule allows port 80 from your IP
```

### 500 Internal Server Error

**Symptom:** Browser shows HTTP 500 error

**Solutions:**
```powershell
# Enable detailed errors temporarily
notepad C:\inetpub\wwwroot\mojoportal\Web.config

# Change: <customErrors mode="On" /> to <customErrors mode="Off" />
# Save and refresh browser to see actual error

# Check Event Viewer
Get-EventLog -LogName Application -Newest 10 -EntryType Error

# Common causes:
# 1. Missing DLL - rebuild and redeploy
# 2. Wrong .NET version - verify app pool uses v4.0
# 3. Permission issues - re-apply IIS_IUSRS permissions
```

### Database Connection Errors

**Symptom:** "Cannot connect to database" error

**Solutions:**
```powershell
# Test connectivity
Test-NetConnection -ComputerName "yourserver.database.windows.net" -Port 1433

# Verify connection string
notepad C:\inetpub\wwwroot\mojoportal\user.config

# Check Azure SQL firewall
# Portal → SQL Server → Networking → Verify VM IP is allowed

# Restart IIS
iisreset
```

### Application Pool Crashes

**Symptom:** w3wp.exe crashes, site becomes unavailable

**Solutions:**
```powershell
# Check Event Viewer for crash details
Get-EventLog -LogName Application -Source "Application Error" -Newest 5

# Increase memory limit
Set-ItemProperty IIS:\AppPools\mojoPortalAppPool -Name recycling.periodicRestart.memory -Value 0

# Enable crash dumps for analysis
# IIS Manager → Application Pools → mojoPortalAppPool → Advanced Settings
# Enable Dump → True
```

### Slow Performance

**Symptom:** Pages take > 5 seconds to load

**Solutions:**
```powershell
# Check database performance
# Azure Portal → SQL Database → Query Performance Insight

# Increase Azure SQL tier if needed
# Azure Portal → SQL Database → Compute + storage

# Enable output caching (see Performance Tuning section)

# Check IIS logs for slow requests
$logPath = "C:\inetpub\logs\LogFiles\W3SVC*"
Get-ChildItem $logPath -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | Get-Content | Where-Object { $_ -match " [5-9][0-9]{3} " }
```

---

## Maintenance Procedures

### Daily Tasks
```powershell
# Check site availability
Invoke-WebRequest -Uri "http://your-site-ip" -UseBasicParsing

# Check for errors
Get-EventLog -LogName Application -After (Get-Date).AddHours(-24) -EntryType Error | Where-Object { $_.Source -like "*ASP.NET*" }
```

### Weekly Tasks
```powershell
# Review IIS logs
# Review Azure SQL performance metrics
# Check disk space
Get-PSDrive C | Select-Object Used, Free

# Windows Updates
Start-Process ms-settings:windowsupdate
```

### Monthly Tasks
- Review and test backups
- Update application if new version available
- Review security settings
- Check SSL certificate expiration

---

## Rollback Procedures

### If Deployment Fails

**Rollback to Previous Version:**
```powershell
# Stop IIS site
Stop-Website -Name "mojoPortal"

# Remove current deployment
Remove-Item C:\inetpub\wwwroot\mojoportal\* -Recurse -Force

# Restore from backup
Copy-Item -Path "D:\Backups\mojoPortal-YYYYMMDD\*" -Destination "C:\inetpub\wwwroot\mojoportal" -Recurse -Force

# Start site
Start-Website -Name "mojoPortal"

# Verify
Invoke-WebRequest -Uri "http://localhost" -UseBasicParsing
```

### If Database Schema Corrupted

**Restore Azure SQL Database:**
1. Azure Portal → SQL Database
2. Click "Restore"
3. Select restore point
4. Create new database or overwrite
5. Update connection string in user.config
6. Restart IIS

---

## Quick Reference Commands

### Essential Commands
```powershell
# Restart IIS
iisreset

# Check site status
Get-Website -Name "mojoPortal"

# Start/Stop site
Start-Website -Name "mojoPortal"
Stop-Website -Name "mojoPortal"

# View recent errors
Get-EventLog -LogName Application -Newest 10 -EntryType Error

# Test database connectivity
Test-NetConnection -ComputerName "server.database.windows.net" -Port 1433

# Get public IP
(Invoke-WebRequest -Uri "https://api.ipify.org").Content

# Check disk space
Get-PSDrive C | Select-Object Used, Free
```

### File Locations
```
Application Files: C:\inetpub\wwwroot\mojoportal
IIS Logs:          C:\inetpub\logs\LogFiles
Event Logs:        Event Viewer → Windows Logs → Application
Configuration:     C:\inetpub\wwwroot\mojoportal\user.config
Web Config:        C:\inetpub\wwwroot\mojoportal\Web.config
```

---

## Support and Resources

### Official Documentation
- mojoPortal Docs: https://www.mojoportal.com/documentation
- IIS Documentation: https://docs.microsoft.com/en-us/iis/
- Azure SQL: https://docs.microsoft.com/en-us/azure/sql-database/

### Community Support
- mojoPortal Forums: https://www.mojoportal.com/forums
- GitHub Issues: https://github.com/i7MEDIA/mojoportal/issues

### Emergency Contacts
- Azure Support: https://portal.azure.com (Support + Troubleshooting)
- List your team contacts here

---

## Deployment Summary

**Completed Deployment Includes:**
- ✅ Windows Server VM with IIS
- ✅ .NET Framework 4.8.1 Runtime and Developer Pack
- ✅ mojoPortal application deployed to IIS
- ✅ Azure SQL Database configured and connected
- ✅ Database schema initialized
- ✅ Admin account created
- ✅ Security settings configured
- ✅ Performance optimizations applied

**Next Steps:**
1. Configure HTTPS/SSL certificate
2. Set up automated backups
3. Configure domain name (if applicable)
4. Customize site appearance and content
5. Configure email settings
6. Add additional users
7. Install additional features/plugins as needed

---

**Document Version:** 1.0
**Last Updated:** 2025-10-07
**Tested On:** Windows Server 2022, Azure SQL Database
**mojoPortal Version:** 2.9.x
