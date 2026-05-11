#!/usr/bin/env node
/**
 * Clone starter.api into a new backend API — one command, zero manual edits.
 *
 * Usage:
 *   node clone.js <name> [port]
 *
 * Examples:
 *   node clone.js pr-dsc            → Creates ../pr-dsc.api/ on port 5001
 *   node clone.js pr-ksa 5200       → Creates ../pr-ksa.api/ on port 5200
 *   node clone.js referensi 5300    → Creates ../referensi.api/ on port 5300
 *
 * What it does:
 *   1. Copy starter.api → {name}.api/
 *   2. Rename .csproj and .sln files
 *   3. Replace all "starter" references with the new name
 *   4. Update appsettings.json (DB name, IAM BackendName, port)
 *   5. Update launchSettings.json (port)
 *   6. Clean up: bin/, obj/, Migrations/, .git/, clone.js
 */

const fs   = require('fs');
const path = require('path');

// ─── Parse arguments ────────────────────────────────────────

const [, , name, portStr] = process.argv;

if (!name) {
  console.log(`
  Usage:  node clone.js <name> [port]

  Examples:
    node clone.js pr-dsc
    node clone.js pr-ksa 5200
    node clone.js referensi 5300

  Arguments:
    name   lowercase, hyphens allowed (e.g., pr-dsc, referensi, pengelolaan-utang)
    port   optional port number (default: 5001)
  `);
  process.exit(1);
}

if (!/^[a-z][a-z0-9-]*$/.test(name)) {
  console.error(`\n  ❌ Name must be lowercase letters, numbers, and hyphens only.\n     Example: pr-dsc, referensi, pengelolaan-utang\n`);
  process.exit(1);
}

const port = portStr ? parseInt(portStr, 10) : 5001;
if (isNaN(port) || port < 1024 || port > 65535) {
  console.error(`\n  ❌ Port must be between 1024 and 65535.\n`);
  process.exit(1);
}

// ─── Derive names ────────────────────────────────────────────

// pr-dsc → PrDsc (PascalCase for DB name, display name)
const toPascal = str => str
  .split('-')
  .map(s => s.charAt(0).toUpperCase() + s.slice(1))
  .join('');

// pr-dsc → pr_dsc (C# namespace — hyphens not valid)
const toNamespace = str => str.replace(/-/g, '_');

const folderName   = `${name}.api`;                   // pr-dsc.api
const namespace    = `${toNamespace(name)}.api`;       // pr_dsc.api
const dbName       = toNamespace(name);                 // pr_dsc
const displayName  = `${toPascal(name)} API`;          // PrDsc API
const csprojName   = `${name}.api.csproj`;             // pr-dsc.api.csproj
const slnName      = `${name}.api.sln`;                // pr-dsc.api.sln
const dllName      = `${name}.api.dll`;                // pr-dsc.api.dll

// ─── Validate target ─────────────────────────────────────────

const starterDir = __dirname;
const parentDir  = path.dirname(starterDir);
const targetDir  = path.join(parentDir, folderName);

if (fs.existsSync(targetDir)) {
  console.error(`\n  ❌ Folder already exists: ${folderName}/\n`);
  process.exit(1);
}

// ─── Show plan ───────────────────────────────────────────────

console.log(`
  ┌──────────────────────────────────────────────────────┐
  │  🚀  Clone Starter API                               │
  ├──────────────────────────────────────────────────────┤
  │  name             ${name.padEnd(35)}│
  │  folder           ${folderName.padEnd(35)}│
  │  namespace        ${namespace.padEnd(35)}│
  │  .csproj          ${csprojName.padEnd(35)}│
  │  database         ${dbName.padEnd(35)}│
  │  IAM BackendName  ${(name + '.api').padEnd(35)}│
  │  port             ${String(port).padEnd(35)}│
  └──────────────────────────────────────────────────────┘
`);

// ─── Step 1: Copy folder ─────────────────────────────────────

function copyDirSync(src, dest) {
  fs.mkdirSync(dest, { recursive: true });
  for (const entry of fs.readdirSync(src, { withFileTypes: true })) {
    const srcPath  = path.join(src, entry.name);
    const destPath = path.join(dest, entry.name);
    if (entry.isDirectory()) {
      copyDirSync(srcPath, destPath);
    } else {
      fs.copyFileSync(srcPath, destPath);
    }
  }
}

console.log(`  📁 Copying starter.api → ${folderName}...`);
copyDirSync(starterDir, targetDir);

// ─── Step 2: Remove artifacts ────────────────────────────────

console.log('  🧹 Removing build artifacts...');
for (const dir of ['bin', 'obj', 'Migrations', '.git', 'nohup.out', 'iam.plugin.1.0.0.nupkg', 'bin\\Debug', 'bin\\Release']) {
  const p = path.join(targetDir, dir);
  if (fs.existsSync(p)) {
    fs.rmSync(p, { recursive: true, force: true });
    console.log(`     🗑️  Removed ${dir}`);
  }
}

// Remove clone.js from the new project
const clonePath = path.join(targetDir, 'clone.js');
if (fs.existsSync(clonePath)) {
  fs.unlinkSync(clonePath);
  console.log('     🗑️  Removed clone.js');
}

// ─── Step 3: Rename .csproj and .sln ─────────────────────────

console.log('  📝 Renaming project files...');

const oldCsproj = path.join(targetDir, 'starter.api.csproj');
const newCsproj = path.join(targetDir, csprojName);
if (fs.existsSync(oldCsproj)) {
  fs.renameSync(oldCsproj, newCsproj);
  console.log(`     ✅ starter.api.csproj → ${csprojName}`);
}

const oldSln = path.join(targetDir, 'starter.api.sln');
const newSln = path.join(targetDir, slnName);
if (fs.existsSync(oldSln)) {
  fs.renameSync(oldSln, newSln);
  console.log(`     ✅ starter.api.sln → ${slnName}`);
}

// ─── Step 4: Replace content in text files ───────────────────

console.log('  🔄 Replacing content...');

const TEXT_EXTENSIONS = new Set([
  '.cs', '.csproj', '.sln', '.json', '.xml', '.yaml', '.yml',
  '.dockerfile', '.md', '.sh', '.txt', '.env',
]);

function replaceInFile(filePath) {
  const ext = path.extname(filePath).toLowerCase();
  if (!TEXT_EXTENSIONS.has(ext) && path.basename(filePath) !== 'Dockerfile') return;

  let content = fs.readFileSync(filePath, 'utf8');
  const original = content;

  // Order matters — more specific first
  content = content
    .replaceAll('starter.api.dll',   dllName)           // Dockerfile ENTRYPOINT
    .replaceAll('starter.api.csproj', csprojName)        // .sln references
    .replaceAll('starter_api',        toNamespace(name) + '_api')  // snake_case namespace variant
    .replaceAll('starter.api',        namespace)         // namespace, csproj references
    .replaceAll('starter_db',         dbName)             // connection string
    .replaceAll('Starter API',        displayName)        // Swagger title
    .replaceAll('"starter"',          `"${name}"`)        // JSON string values
    .replaceAll("'starter'",          `'${name}'`);       // single-quoted string values

  if (content !== original) {
    fs.writeFileSync(filePath, content);
  }
}

function walkAndReplace(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const fullPath = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      walkAndReplace(fullPath);
    } else {
      replaceInFile(fullPath);
    }
  }
}

walkAndReplace(targetDir);
console.log('     ✅ All references updated');

// ─── Step 5: Update appsettings.json ─────────────────────────

console.log('  📝 Updating appsettings.json...');

const appsettingsPath = path.join(targetDir, 'appsettings.json');
if (fs.existsSync(appsettingsPath)) {
  const settings = JSON.parse(fs.readFileSync(appsettingsPath, 'utf8'));

  // Update connection string DB name
  if (settings.ConnectionStrings?.DefaultConnection) {
    settings.ConnectionStrings.DefaultConnection =
      settings.ConnectionStrings.DefaultConnection.replace('starter_db', dbName);
  }

  // Update IAM BackendName
  if (settings.IAM) {
    settings.IAM.BackendName = `${name}.api`;
    // Clear the Authorization token — must be set per-project
    settings.IAM.Authorization = 'Bearer <your-admin-token>';
  }

  fs.writeFileSync(appsettingsPath, JSON.stringify(settings, null, 2) + '\n');
  console.log('     ✅ appsettings.json updated');
}

// ─── Step 6: Update appsettings.Development.json ─────────────

const devSettingsPath = path.join(targetDir, 'appsettings.Development.json');
if (fs.existsSync(devSettingsPath)) {
  const devSettings = JSON.parse(fs.readFileSync(devSettingsPath, 'utf8'));

  if (devSettings.ConnectionStrings?.DefaultConnection) {
    devSettings.ConnectionStrings.DefaultConnection =
      devSettings.ConnectionStrings.DefaultConnection.replace('starter_db', dbName);
  }

  if (devSettings.IAM) {
    devSettings.IAM.Authorization = 'Bearer <your-dev-token>';
    delete devSettings.IAM.AppId;  // Must be set after registering in IAM
  }

  if (devSettings.App) {
    devSettings.App.Title = displayName;
  }

  fs.writeFileSync(devSettingsPath, JSON.stringify(devSettings, null, 2) + '\n');
  console.log('     ✅ appsettings.Development.json updated');
}

// ─── Step 7: Update launchSettings.json ──────────────────────

const launchPath = path.join(targetDir, 'Properties', 'launchSettings.json');
if (fs.existsSync(launchPath)) {
  let launch = fs.readFileSync(launchPath, 'utf8');
  // Replace all port occurrences
  launch = launch.replaceAll('5001', String(port));
  fs.writeFileSync(launchPath, launch);
  console.log(`     ✅ launchSettings.json → port ${port}`);
}

// ─── Step 8: Clean up demo files ─────────────────────────────

console.log('  🧹 Removing demo controllers, services, models, DTOs...');

const demoFiles = [
  'Controllers/ProductController.cs',
  'Controllers/CustomerController.cs',
  'Services/ProductService.cs',
  'Services/CustomerService.cs',
  'Interfaces/IProductService.cs',
  'Interfaces/ICustomerService.cs',
  'Models/Product.cs',
  'Models/Customer.cs',
  'DTOs/ProductDto.cs',
  'DTOs/CustomerDto.cs',
];

for (const rel of demoFiles) {
  const p = path.join(targetDir, rel);
  if (fs.existsSync(p)) {
    fs.unlinkSync(p);
    console.log(`     🗑️  Removed ${rel}`);
  }
}

// Reset ApplicationDbContext to clean version (no Product/Customer)
console.log('  📝 Resetting ApplicationDbContext...');
fs.writeFileSync(path.join(targetDir, 'Data/ApplicationDbContext.cs'),
`namespace ${namespace}.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Add your DbSet properties here:
    // public DbSet<MyEntity> MyEntities => Set<MyEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure entities here:
        // modelBuilder.Entity<MyEntity>(entity =>
        // {
        //     entity.HasQueryFilter(e => !e.IsDeleted);
        //     entity.HasIndex(e => e.CreatedAt);
        // });
    }
}
`);
console.log('     ✅ Data/ApplicationDbContext.cs reset');

// Reset DbSeeder to clean version
console.log('  📝 Resetting DbSeeder...');
fs.writeFileSync(path.join(targetDir, 'Data/DbSeeder.cs'),
`namespace ${namespace}.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(WebApplication app, CancellationToken ct = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await dbContext.Database.MigrateAsync(ct);

        // Add your seed data here:
        // if (!await dbContext.MyEntities.AnyAsync(ct))
        // {
        //     await dbContext.MyEntities.AddRangeAsync(new List<MyEntity> { ... }, ct);
        //     await dbContext.SaveChangesAsync(ct);
        //     logger.LogInformation("Seed completed: MyEntities inserted.");
        // }

        logger.LogInformation("Database migration completed.");
    }
}
`);
console.log('     ✅ Data/DbSeeder.cs reset');

// Remove demo service registrations from Program.cs
console.log('  📝 Cleaning Program.cs service registrations...');
const programPath = path.join(targetDir, 'Program.cs');
if (fs.existsSync(programPath)) {
  let program = fs.readFileSync(programPath, 'utf8');
  program = program
    .replace('builder.Services.AddScoped<IProductService, ProductService>();\n', '')
    .replace('builder.Services.AddScoped<ICustomerService, CustomerService>();\n', '')
    .replace(
      '// Register application services',
      '// Register application services\n// builder.Services.AddScoped<IMyService, MyService>();'
    );
  fs.writeFileSync(programPath, program);
  console.log('     ✅ Program.cs service registrations cleared');
}

// ─── Done ────────────────────────────────────────────────────

console.log(`
  ─────────────────────────────────────────────────────
  ✅ Done! Created: ../${folderName}/

  Next steps:
    1. Create PostgreSQL database:
         createdb ${dbName}

    2. Update tokens in appsettings.Development.json:
         IAM.Authorization → your dev JWT token
         IAM.AppId         → UUID after registering in IAM

    3. Run migrations & start:
         cd ../${folderName}
         dotnet ef migrations add InitialCreate
         dotnet ef database update
         dotnet run

    4. Register in IAM Database (tabel apps):
         key:          ${name}
         name:         ${displayName}
         backend_name: ${name}.api

    API: http://localhost:${port}
    Swagger: http://localhost:${port}/swagger
  ─────────────────────────────────────────────────────
`);
