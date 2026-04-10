# Starter API

A .NET 10 Web API project template with Kemenkeu IAM integration, following best practices for enterprise applications.

## Features

- ✅ **.NET 10** Web API
- ✅ **Kemenkeu IAM** integration via `iam.plugin`
- ✅ **Standard API Response** wrapper with success/error handling
- ✅ **PostgreSQL** database with Entity Framework Core
- ✅ **JWT Authentication** with Kemenkeu SSO
- ✅ **Serilog** logging (Console + Seq)
- ✅ **Swagger/OpenAPI** documentation
- ✅ **CRUD operations** with soft delete pattern
- ✅ **Repository/Service pattern** with interfaces
- ✅ **Docker** support

## Project Structure

```
starter.api/
├── Controllers/        # API endpoints
├── Services/           # Business logic implementation
├── Interfaces/         # Service contracts
├── Models/             # Entity models
├── DTOs/               # Data transfer objects
├── Data/               # Database context
├── Program.cs          # Application entry point
├── appsettings.json    # Configuration
└── Dockerfile          # Container definition
```

## Prerequisites

- .NET 10 SDK
- PostgreSQL 15+
- Node.js (for `clone.js`)
- Docker (optional)

## Creating a New API from This Template

```bash
cd starter.api
node clone.js <name> [port]

# Examples:
node clone.js pr-dsc            # → ../pr-dsc.api/ on port 5001
node clone.js pr-ksa 5200       # → ../pr-ksa.api/ on port 5200
node clone.js referensi 5300    # → ../referensi.api/ on port 5300
```

The script automatically:
- Copies all files to `../{name}.api/`
- Renames `.csproj` and `.sln`
- Replaces all `starter` namespace references
- Updates DB name, IAM BackendName, and port
- Removes build artifacts and `clone.js` from the new project

After cloning, follow the printed **Next steps** to create the database and run migrations.

---

## Quick Start (running starter.api directly)

### 1. Update Configuration

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=StarterDatabase;Username=postgres;Password=yourpassword"
  },
  "JWT": {
    "Authority": "https://sso.kemenkeu.go.id",
    "Audience": "starter-api"
  },
  "IAM": {
    "BackendName": "starter.api",
    "BaseUri": "http://localhost:5094",
    "Authorization": "Bearer <your-admin-token>"
  }
}
```

### 2. Create Database

```bash
# Create PostgreSQL database
createdb StarterDatabase

# Run migrations
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 3. Run the API

```bash
cd starter.api
dotnet restore
dotnet run
```

API will be available at: `http://localhost:5000`  
Swagger UI: `http://localhost:5000/swagger`

## Database Migrations

```bash
# Add new migration
dotnet ef migrations add <MigrationName>

# Apply migrations
dotnet ef database update

# Rollback migration
dotnet ef database update <PreviousMigrationName>

# Remove last migration
dotnet ef migrations remove
```

## API Endpoints

### Products

| Method | Endpoint | Permission | Description |
|--------|----------|------------|-------------|
| GET | `/api/product` | `product:view` | Get all products |
| GET | `/api/product/paged` | `product:view` | Get paginated products |
| GET | `/api/product/{id}` | `product:view` | Get product by ID |
| POST | `/api/product` | `product:create` | Create new product |
| PUT | `/api/product/{id}` | `product:update` | Update product |
| DELETE | `/api/product/{id}` | `product:delete` | Soft delete product |
| DELETE | `/api/product/{id}/hard` | `product:delete:hard` | Hard delete product |

### Health Check

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/healthz` | Health check endpoint |

## Standard Response Format

### Success Response
```json
{
  "success": true,
  "message": "Operation successful",
  "data": { ... },
  "errors": null,
  "timestamp": "2026-02-12T10:30:00Z"
}
```

### Error Response
```json
{
  "success": false,
  "message": "Error message",
  "data": null,
  "errors": { "field": ["error details"] },
  "timestamp": "2026-02-12T10:30:00Z"
}
```

### Paginated Response
```json
{
  "success": true,
  "message": "Operation successful",
  "data": [...],
  "page": 1,
  "pageSize": 10,
  "totalCount": 100,
  "totalPages": 10,
  "errors": null,
  "timestamp": "2026-02-12T10:30:00Z"
}
```

## Kemenkeu IAM Integration

### Setup

1. **Register API with IAM**  
   The API automatically provisions its routes with `iam.api` on startup via `app.ProvisionKemenkeuIam()`.

2. **Configure IAM Settings**  
   Update `appsettings.json` with correct IAM base URI and authorization token.

3. **Use Authorization Attributes**  
   Protect endpoints with `[KemenkeuAuthorize("permission:action")]`:

   ```csharp
   [HttpGet]
   [KemenkeuAuthorize("product:view")]
   public async Task<ActionResult> GetAll()
   {
       // Your code
   }
   ```

### IAM Permissions for Products

Add these to IAM database:

```sql
-- In iam.api database
INSERT INTO Policies (Name, MatchingExpression, RequiredFields)
VALUES 
  ('Product View', 'product:view', ''),
  ('Product Create', 'product:create', ''),
  ('Product Update', 'product:update', ''),
  ('Product Delete', 'product:delete', ''),
  ('Product Hard Delete', 'product:delete:hard', '');
```

## Docker Deployment

### Build Image

```bash
docker build -t starter-api:latest .
```

### Run Container

```bash
docker run -d \
  -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Host=db;Database=StarterDatabase;Username=postgres;Password=postgres" \
  -e JWT__Authority="https://sso.kemenkeu.go.id" \
  -e JWT__Audience="starter-api" \
  -e IAM__BaseUri="http://iam-api:8080" \
  --name starter-api \
  starter-api:latest
```

## Development Guidelines

### Adding New Entity

1. Create model in `Models/` inheriting from `BaseEntity`
2. Create DTOs in `DTOs/` (e.g., `CreateXxxDto`, `UpdateXxxDto`, `XxxDto`)
3. Create interface in `Interfaces/` (e.g., `IXxxService`)
4. Implement service in `Services/`
5. Create controller in `Controllers/`
6. Register service in `Program.cs`: `builder.Services.AddScoped<IXxxService, XxxService>()`
7. Add DbSet to `ApplicationDbContext`
8. Create and apply migration

### Code Conventions

- Use **snake_case** for database columns/tables (automatic via EF Core convention)
- Use **PascalCase** for C# classes, methods, properties
- Use **camelCase** for parameters and local variables
- Always inherit from `BaseEntity` for audit fields
- Use soft delete pattern (set `IsDeleted = true`)
- Return `ApiResponse<T>` from all service methods
- Use dependency injection for all services
- Log errors with structured logging (Serilog)

## Troubleshooting

### Database Connection Failed
- Verify PostgreSQL is running
- Check connection string in `appsettings.json`
- Ensure database exists: `createdb StarterDatabase`

### IAM Provisioning Failed
- Check `iam.api` is running and accessible
- Verify IAM configuration in `appsettings.json`
- Ensure authorization token is valid

### Migration Errors
- Clean and rebuild: `dotnet clean && dotnet build`
- Remove failed migration: `dotnet ef migrations remove`
- Ensure PostgreSQL connection is working

## Related Projects

- [iam.api](../iam.api/README.md) - IAM backend API
- [iam.plugin](../iam.plugin/) - Shared IAM integration library
- [dashboard.api](../dashboard.api/README.md) - Dashboard/Widget API

## License

Ministry of Finance - Republic of Indonesia
