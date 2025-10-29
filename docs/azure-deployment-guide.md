# Complete Build and Deployment Guide for mojoPortal on Azure VM

## Overview
This guide documents the complete process of deploying an **ASP.NET Web Forms** application (mojoPortal) written in **C#** using **.NET Framework 4.8.1** to a **Windows Server VM** with **IIS** and **Azure SQL Database**.

---

## Part 1: Build Process

### What is Building?
**Building** converts human-readable source code (C#) into machine-executable files (DLLs and EXEs).

### Steps We Took:

#### 1. **Installed Visual Studio**
```powershell
# Visual Studio is the IDE (Integrated Development Environment) for .NET
```

**Why?** Visual Studio includes:
- **MSBuild** - The build engine that compiles C# code
- **C# Compiler (csc.exe)** - Converts .cs files to .dll files
- **NuGet** - Package manager for dependencies

**Principle:** You can't run source code directly - it must be compiled first.

---

#### 2. **Installed .NET Framework 4.8.1 Developer Pack**
```powershell
# Downloaded from Microsoft
```

**What it contains:**
- **Reference Assemblies** - Interface definitions for .NET Framework APIs
- **Targeting Pack** - Allows compiler to target specific .NET version
- **Build Tools** - MSBuild targets and props files

**Runtime vs Developer Pack:**
- **Runtime** = Libraries to RUN apps (for end users)
- **Developer Pack** = Runtime + tools to BUILD apps (for developers)

**Principle:** To compile against .NET Framework 4.8.1 APIs, you need the targeting pack.

---

#### 3. **Restored NuGet Packages**
```powershell
nuget.exe restore mojoportal.sln
```

**What are NuGet packages?**
- External libraries/dependencies (like npm for Node.js)
- Examples: jQuery, Entity Framework, Newtonsoft.Json

**What happens:**
- Reads `packages.config` files in each project
- Downloads missing packages from nuget.org
- Stores them in `packages/` folder

**Principle:** Modern apps rely on external libraries - NuGet manages these dependencies.

---

#### 4. **Built the Solution**
```powershell
msbuild mojoportal.sln -p:Configuration=Release
```

**What happens during build:**

1. **MSBuild reads .sln file** (solution file)
   - Lists all projects (.csproj files)
   - Defines build order based on dependencies

2. **For each project:**
   - Reads `.csproj` file (project definition in XML)
   - Finds all `.cs` (C# source) files
   - Compiles them using C# compiler
   - Produces output:
     - `.dll` files (compiled libraries)
     - `.exe` files (executables)
     - `.pdb` files (debugging symbols)

3. **Post-build events:**
   - Copies files to output folders
   - mojoPortal has special post-build scripts that copy feature modules to the Web project

**Configuration: Debug vs Release**
- **Debug** - Includes debugging symbols, no optimization, larger files
- **Release** - Optimized, smaller files, for production

**Build output locations:**
- Each project: `bin/Release/` folder
- Web project: `Web/bin/` folder contains all compiled DLLs

**Principle:** Building transforms source code into executable assemblies that the .NET runtime can execute.

---

## Part 2: IIS (Internet Information Services)

### What is IIS?

**IIS** is Microsoft's web server (like Apache or Nginx for Linux).

**Architecture:**
```
Internet → IIS → Application Pool → ASP.NET Runtime → Your App
```

### Components:

#### 1. **Application Pool**
```powershell
New-WebAppPool -Name "mojoPortalAppPool"
```

**What it is:**
- Isolated process that hosts web applications
- Each pool runs as `w3wp.exe` (worker process)

**Why use it:**
- **Isolation** - If one app crashes, others keep running
- **Security** - Each pool can run under different identities
- **Resource management** - Memory/CPU limits per pool

**Settings we configured:**
- **.NET CLR Version** = v4.0 (this runs 4.8.1 apps)
- **Pipeline mode** = Integrated (default, allows .NET to handle all requests)

---

#### 2. **Website**
```powershell
New-Website -Name "mojoPortal" -Port 80 -PhysicalPath "C:\inetpub\wwwroot\mojoportal"
```

**What it is:**
- Binding between:
  - **IP address + port** (172.174.108.210:80)
  - **Physical files** (C:\inetpub\wwwroot\mojoportal)
  - **Application pool** (mojoPortalAppPool)

**How it works:**
1. Browser requests `http://172.174.108.210/Default.aspx`
2. IIS receives request on port 80
3. IIS routes to "mojoPortal" website
4. Passes to "mojoPortalAppPool" application pool
5. ASP.NET runtime processes the .aspx file
6. Returns HTML to browser

---

#### 3. **File Permissions**
```powershell
icacls "C:\inetpub\wwwroot\mojoportal" /grant "IIS_IUSRS:(OI)(CI)F" /T
```

**Why needed:**
- IIS worker process runs as `IIS_IUSRS` identity
- Needs permissions to:
  - Read files (.aspx, .dll, images, CSS)
  - Write files (uploads, logs, cache)

**Permission breakdown:**
- `IIS_IUSRS` = Built-in group for IIS
- `(OI)(CI)` = Object Inherit + Container Inherit (applies to subfolders)
- `F` = Full control
- `/T` = Recursive (all subdirectories)

---

## Part 3: ASP.NET Web Forms Architecture

### What is ASP.NET Web Forms?

**Technology stack:**
- Framework for building dynamic web pages
- Uses `.aspx` files (markup) + `.aspx.cs` files (C# code-behind)
- Server-side rendering (HTML generated on server)

**Request lifecycle:**
```
Browser → IIS → ASP.NET HttpRuntime → HttpApplication → Page lifecycle → Render HTML → Response
```

### Key Files:

#### 1. **Web.config**
```xml
<configuration>
  <system.web>
    <compilation targetFramework="4.8.1" />
  </system.web>
</configuration>
```

**What it is:**
- XML configuration file for ASP.NET apps
- Controls app behavior, security, modules, handlers

**Common settings:**
- `compilation` - Debug/release mode, target framework
- `authentication` - How users log in
- `authorization` - Who can access what
- `connectionStrings` - Database connections (but mojoPortal uses user.config)

---

#### 2. **user.config**
```xml
<appSettings>
  <add key="MSSQLConnectionString" value="Server=..." />
</appSettings>
```

**What it is:**
- mojoPortal-specific configuration file
- Not standard ASP.NET (custom to mojoPortal)
- Stores database connection strings

**Why separate from Web.config:**
- Easier to update without touching main config
- Can be excluded from source control (contains secrets)

---

#### 3. **bin/ folder**
Contains compiled assemblies:
- `mojoPortal.Web.dll` - Main web application
- `mojoPortal.Business.dll` - Business logic layer
- `mojoPortal.Data.MSSQL.dll` - Database access for SQL Server
- Third-party DLLs - Dependencies (Newtonsoft.Json, etc.)

**How ASP.NET uses them:**
- On first request, ASP.NET loads all DLLs from bin/
- Creates AppDomain (isolated execution context)
- Keeps them in memory for performance
- Reloads if DLLs change

---

## Part 4: Database Setup

### Azure SQL Database

**What we created:**
- **SQL Server** - Database engine instance (managed by Microsoft)
- **SQL Database** - Actual database within the server

**Architecture:**
```
mojoPortal → ADO.NET → TDS Protocol (port 1433) → Azure SQL Server → mojoportal-db
```

### Connection String Breakdown:
```
Server=tcp:mojoportal-sql-server.database.windows.net,1433;
Initial Catalog=mojoportal-db;
User ID=mojoadmin;
Password=********;
Encrypt=True;
```

**Components:**
- `Server` - Hostname + port of SQL Server
- `tcp:` - Use TCP/IP protocol
- `Initial Catalog` - Database name
- `User ID` / `Password` - SQL authentication credentials
- `Encrypt=True` - TLS encryption for data in transit
- `TrustServerCertificate=False` - Verify server certificate

### Firewall Rules:

**Why needed:**
- Azure SQL blocks all connections by default
- Must explicitly allow IP addresses

**Rules we created:**
1. **Allow VM IP** - Your VM can connect
2. **Allow Azure Services** - Azure resources can connect

---

### mojoPortal Setup Process:

When you browse to `/Setup/Default.aspx`:

1. **Checks connection string** in user.config
2. **Tests database connection**
3. **Checks if schema exists**
4. **Runs SQL scripts** to create:
   - Tables (Users, Sites, Pages, Modules, etc.)
   - Stored procedures
   - Indexes
   - Default data

**Schema versions:**
- mojoPortal tracks installed version
- Can upgrade schema incrementally
- Scripts in `Data/MSSQL/` folder

---

## Part 5: Multi-Database Support

### mojoPortal's Architecture:

```
mojoPortal.Business (business logic)
        ↓
mojoPortal.Data.MSSQL  ← Selected via build configuration
mojoPortal.Data.MySQL
mojoPortal.Data.pgsql
mojoPortal.Data.SQLite
```

**How it works:**
1. **Build configuration** determines which data layer compiles
   - Debug/Release → MSSQL
   - Debug - MySql/Release - MySql → MySQL

2. **Data projects** contain database-specific code:
   - SQL syntax differs between databases
   - Each has own stored procedures

3. **Business layer** calls data layer via interfaces
   - Doesn't care which database is used
   - Provider pattern for abstraction

---

## Part 6: Key .NET Concepts

### 1. **Assemblies (DLL/EXE)**

**What they are:**
- Compiled code packaged as files
- Contain IL (Intermediate Language) code
- Include metadata (types, methods, dependencies)

**DLL vs EXE:**
- **DLL** = Library (can't run standalone)
- **EXE** = Executable (has entry point)

**Strong naming:**
- Assemblies can be signed with keys
- Ensures authenticity and version control

---

### 2. **GAC (Global Assembly Cache)**

**What it is:**
- System-wide repository for shared assemblies
- Located at `C:\Windows\Microsoft.NET\assembly`

**When used:**
- .NET Framework assemblies (System.dll, etc.)
- Shared libraries across multiple apps

**mojoPortal doesn't use GAC** - all DLLs are in bin/ (private deployment)

---

### 3. **AppDomain**

**What it is:**
- Isolated execution environment within a process
- IIS creates one AppDomain per web application

**Benefits:**
- Security boundary
- Unload without stopping process
- Separate configuration per domain

**Recycling:**
- When Web.config or bin/ changes, AppDomain restarts
- Causes brief downtime as new domain initializes

---

### 4. **CLR (Common Language Runtime)**

**What it is:**
- Virtual machine that runs .NET code
- Provides:
  - JIT compilation (IL → native code)
  - Garbage collection (memory management)
  - Exception handling
  - Security

**Versions:**
- CLR 2.0 → .NET Framework 2.0-3.5
- CLR 4.0 → .NET Framework 4.0-4.8.1

---

## Part 7: Complete Deployment Flow

### Summary of What Happened:

```
1. Source Code (GitHub)
   ↓
2. NuGet Restore (download dependencies)
   ↓
3. MSBuild (compile C# → DLL)
   ↓
4. Copy to IIS directory
   ↓
5. Configure IIS (site + app pool)
   ↓
6. Configure database connection
   ↓
7. Run setup (create database schema)
   ↓
8. Application ready
```

### Why Each Step Matters:

| Step | Purpose | Without It |
|------|---------|-----------|
| Visual Studio | Provides build tools | Can't compile C# code |
| Developer Pack | Target .NET 4.8.1 | Build errors (missing APIs) |
| NuGet Restore | Get dependencies | Build errors (missing libraries) |
| MSBuild | Compile source | No executable code |
| Copy to IIS | Deploy files | IIS has nothing to serve |
| IIS Configuration | Host web app | Can't access via browser |
| Database Setup | Store data | App has nowhere to save data |
| user.config | Connection info | App can't find database |

---

## Part 8: Key Differences from Other Platforms

### vs Node.js/JavaScript:

| Aspect | .NET Framework | Node.js |
|--------|---------------|---------|
| Language | C# (compiled) | JavaScript (interpreted) |
| Runtime | CLR | V8 Engine |
| Build | Required (MSBuild) | Not required (unless TypeScript) |
| Web Server | IIS (separate process) | Built-in (http.createServer) |
| Deployment | Copy DLLs | Copy .js files |
| Config | XML (Web.config) | JSON/JS files |

### vs Java:

| Aspect | .NET Framework | Java |
|--------|---------------|------|
| Language | C# | Java |
| Runtime | CLR | JVM |
| Web Server | IIS | Tomcat/Jetty |
| Build Tool | MSBuild | Maven/Gradle |
| Package Manager | NuGet | Maven Central |
| Deployment Unit | DLL assemblies | JAR/WAR files |

---

## Part 9: Production Considerations

### Security Hardening:

1. **Disable Setup page**
```xml
<appSettings>
  <add key="DisableSetup" value="true" />
</appSettings>
```

2. **Use HTTPS**
- Install SSL certificate
- Redirect HTTP → HTTPS

3. **Limit database permissions**
- Don't use admin account in connection string
- Create app-specific user with minimal permissions

4. **Configure Web.config**
```xml
<compilation debug="false" />  <!-- Disable debug mode -->
<customErrors mode="On" />     <!-- Hide error details -->
```

---

### Performance Optimization:

1. **Enable output caching**
2. **Use CDN for static files**
3. **Configure connection pooling**
4. **Monitor Application Pool recycling**

---

### Monitoring:

1. **IIS Logs** - `C:\inetpub\logs`
2. **Event Viewer** - Windows → Application logs
3. **Azure Portal** - SQL Database metrics
4. **Application Insights** - (optional, costs extra)

---

## Glossary of Terms

- **Assembly** - Compiled code package (.dll or .exe)
- **AppDomain** - Isolated execution environment
- **ASP.NET** - Web framework for .NET
- **CLR** - Common Language Runtime (executes .NET code)
- **DLL** - Dynamic Link Library (compiled code)
- **GAC** - Global Assembly Cache
- **IIS** - Internet Information Services (web server)
- **IL** - Intermediate Language (compiled C# code)
- **JIT** - Just-In-Time compilation (IL → native code)
- **MSBuild** - Build engine for .NET
- **NuGet** - Package manager for .NET
- **TDS** - Tabular Data Stream (SQL Server protocol)
- **Web.config** - ASP.NET configuration file
- **w3wp.exe** - IIS worker process

---

## Quick Reference: Deployment Checklist

### Prerequisites
- [ ] Windows Server 2019/2022 VM
- [ ] IIS installed with ASP.NET 4.5
- [ ] .NET Framework 4.8.1 Runtime
- [ ] Azure SQL Database created
- [ ] Firewall rules configured

### Build Steps
- [ ] Install Visual Studio or Build Tools
- [ ] Install .NET Framework 4.8.1 Developer Pack
- [ ] Clone source code
- [ ] Restore NuGet packages: `nuget.exe restore mojoportal.sln`
- [ ] Build solution: `msbuild mojoportal.sln -p:Configuration=Release`

### Deployment Steps
- [ ] Copy Web folder to `C:\inetpub\wwwroot\mojoportal`
- [ ] Grant IIS_IUSRS permissions
- [ ] Create Application Pool (mojoPortalAppPool, .NET v4.0)
- [ ] Create IIS Website (port 80, bind to app pool)
- [ ] Copy user.config.sample to user.config
- [ ] Update connection string in user.config
- [ ] Start IIS site
- [ ] Browse to `/Setup/Default.aspx`
- [ ] Wait for database initialization
- [ ] Login with admin credentials
- [ ] Change admin password

### Post-Deployment
- [ ] Disable setup page in Web.config
- [ ] Configure HTTPS/SSL
- [ ] Set compilation debug="false"
- [ ] Enable custom errors
- [ ] Configure backups
- [ ] Set up monitoring

---

## Next Steps for Learning

1. **Learn C# basics** - Variables, classes, methods
2. **Understand ASP.NET page lifecycle** - Init, Load, Render
3. **Study ADO.NET** - Database access in .NET
4. **Explore IIS management** - Sites, pools, bindings
5. **Read mojoPortal docs** - Architecture, customization

---

## Troubleshooting Common Issues

### Build Errors

**"Reference assemblies not found"**
- Install .NET Framework 4.8.1 Developer Pack

**"NuGet packages missing"**
- Run `nuget.exe restore mojoportal.sln`

**"Circular dependency"**
- Use Visual Studio GUI to build instead of msbuild

### Deployment Errors

**"404 Not Found"**
- Check bin folder was copied
- Verify IIS site is started
- Check physical path is correct

**"Cannot connect to database"**
- Verify connection string format
- Check Azure SQL firewall rules
- Test connectivity: `Test-NetConnection -ComputerName server.database.windows.net -Port 1433`

**"Port 80 already in use"**
- Stop "Default Web Site" in IIS
- Or use different port (e.g., 8080)

---

**Congratulations on your first .NET deployment!** 🎉

You've successfully:
- ✅ Built a .NET Framework application
- ✅ Deployed to IIS on Windows Server
- ✅ Configured Azure SQL Database
- ✅ Ran database setup
- ✅ Accessed the application

This is production-ready and follows standard .NET deployment practices.
