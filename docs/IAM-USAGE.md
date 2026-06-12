# Panduan Penggunaan Kemenkeu IAM Plugin

Dokumentasi ini menjelaskan cara menggunakan tiga fitur utama dari `iam.plugin` di project `starter.api`:

1. **[KemenkeuAuthorize](#1-kemenkeuauthorize)** — Proteksi endpoint berdasarkan akses pengguna
2. **[KemenkeuSieve](#2-kemenkeusieve)** — Redaksi field sensitif di response (post-processing)
3. **[KemenkeuScope](#3-kemenkeu-scope)** — Filter data di level query/database (pre-processing)

---

## Cara Kerja Secara Keseluruhan

```
Request masuk
     │
     ▼
[KemenkeuAuthorize]  ← Cek apakah user boleh akses endpoint ini?
     │ ✅ boleh
     ▼
Controller Action Execute
     │
     ▼
[KemenkeuScope]      ← Di dalam service, query DB hanya ambil data yg diizinkan
     │                  (WHERE category IN (...) / WHERE kd_satker IN (...))
     ▼
Response disiapkan
     │
     ▼
[KemenkeuSieve]      ← Field sensitif di-null sebelum response dikirim
     │
     ▼
Response ke client
```

---

## Setup (Program.cs)

Sebelum menggunakan ketiga fitur ini, pastikan konfigurasi di `Program.cs` sudah benar:

```csharp
// Program.cs
using Iam.Plugin.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Daftarkan semua layanan IAM (Authorization filter, Sieve filter, Scope context, HttpClient)
builder.AddKemenkeuIam();

// 2. JWT Authentication (tetap dibutuhkan)
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["JWT:Authority"];
        options.Audience  = builder.Configuration["JWT:Audience"];
        options.RequireHttpsMetadata = false;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// 3. Aktifkan header propagation (meneruskan Authorization header ke IAM server)
app.UseKemenkeuIam();

// ⚠️ Urutan PENTING: UseKemenkeuIam() harus sebelum UseAuthentication()
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 4. Provision: daftarkan semua endpoint ke IAM server saat startup
await app.ProvisionKemenkeuIam();

app.Run();
```

### Konfigurasi `appsettings.json`

```json
{
  "IAM": {
    "AppId": "3b28ac58-3697-44ba-88e0-28bcdd224415",
    "BackendName": "starter-api",
    "BaseUri": "https://demo-coreapbn.kemenkeu.go.id/api/apbn/iam",
    "Authorization": "Bearer <admin-token-untuk-provisioning>"
  },
  "JWT": {
    "Authority": "https://demo-account.kemenkeu.go.id",
    "Audience": "gateway"
  }
}
```

| Key | Keterangan |
|-----|-----------|
| `AppId` | GUID aplikasi yang terdaftar di IAM |
| `BackendName` | Nama unik backend ini di IAM |
| `BaseUri` | URL IAM server |
| `Authorization` | Bearer token untuk provisioning (bukan token user) |

---

## 1. KemenkeuAuthorize

### Apa itu?

`[KemenkeuAuthorize]` adalah attribute untuk mem-proteksi endpoint controller. Setiap request yang masuk akan divalidasi ke IAM server: apakah user boleh mengakses endpoint ini?

Cara kerjanya:
1. Request masuk ke endpoint yang diberi `[KemenkeuAuthorize]`
2. `KemenkeuAuthorizationFilter` memanggil `POST /iam-agent/authorize` ke IAM server
3. IAM server mengecek apakah user (dari JWT token) memiliki akses
4. Jika tidak: **HTTP 403 Forbidden** dikembalikan langsung

### Penggunaan Dasar

**Proteksi semua endpoint dalam satu controller:**

```csharp
using Iam.Plugin.Attributes;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
[KemenkeuAuthorize]  // ← Semua action di controller ini diproteksi
public class ProductController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() { ... }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id) { ... }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto) { ... }
}
```

**Proteksi action tertentu saja:**

```csharp
[ApiController]
[Route("[controller]")]
public class ReportController : ControllerBase
{
    // Endpoint publik — tidak diproteksi IAM
    [HttpGet("public")]
    public IActionResult GetPublicSummary() { ... }

    // Endpoint ini diproteksi
    [HttpGet("detail")]
    [KemenkeuAuthorize]
    public async Task<IActionResult> GetDetail() { ... }
}
```

### Penggunaan dengan Permission Spesifik

Selain proteksi akses dasar, Anda bisa mewajibkan **permission string tertentu**:

```csharp
[ApiController]
[Route("[controller]")]
[KemenkeuAuthorize]  // Semua endpoint butuh akses dasar
public class ProductController : ControllerBase
{
    // Cukup punya akses ke endpoint ini (tanpa cek permission tambahan)
    [HttpGet]
    public async Task<IActionResult> GetAll() { ... }

    // WAJIB punya permission "starter:products:hard-delete"
    [HttpDelete("{id}/hard")]
    [KemenkeuAuthorize("starter:products:hard-delete")]
    public async Task<IActionResult> HardDelete(Guid id) { ... }
}
```

Format permission string mengikuti konvensi: `<app-key>:<resource>:<action>`

Contoh nyata di `starter.api`:
- `starter:products:hard-delete` — menghapus produk secara permanen
- `starter:customers:hard-delete` — menghapus customer secara permanen

### Permission Dikelola di IAM Database

Permission didefinisikan di tabel `Policies` IAM:

```sql
-- Contoh: buat policy untuk hard-delete
INSERT INTO Policies (Name, Permissions) VALUES (
    'Starter Admin',
    '["starter:products:hard-delete", "starter:customers:hard-delete"]'
);

-- Assign policy ke role
INSERT INTO PolicyRole (PolicyId, RoleId) VALUES (@policyId, @roleId);
```

### Contoh Lengkap dari `starter.api`

```csharp
// Controllers/ProductController.cs

[ApiController]
[KemenkeuAuthorize]          // ← Proteksi level controller
[Route("[controller]")]
public class ProductController : ControllerBase
{
    [HttpGet]                // Butuh akses ke endpoint ini
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetAll() { ... }

    [HttpGet("{id}")]        // Butuh akses ke endpoint ini
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetById(Guid id) { ... }

    [HttpPost]               // Butuh akses ke endpoint ini
    public async Task<ActionResult<ApiResponse<ProductDto>>> Create(...) { ... }

    [HttpDelete("{id}")]     // Butuh akses ke endpoint ini
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id) { ... }

    // Endpoint ini TAMBAHAN butuh permission "starter:products:hard-delete"
    [HttpDelete("{id}/hard")]
    [KemenkeuAuthorize("starter:products:hard-delete")]
    public async Task<ActionResult<ApiResponse<bool>>> HardDelete(Guid id) { ... }
}
```

### Troubleshooting KemenkeuAuthorize

| Masalah | Penyebab | Solusi |
|---------|----------|--------|
| Selalu 403 meski user ada | Header Authorization tidak ter-propagate | Pastikan `app.UseKemenkeuIam()` dipanggil **sebelum** `UseAuthentication()` |
| Selalu 403 meski ada permission | IAM server tidak bisa diakses | Periksa `IAM:BaseUri` dan koneksi jaringan |
| 401 Unauthorized | Token JWT expired/invalid | Refresh token dari SSO |
| Endpoint tidak ter-proteksi | Salah menempatkan attribute | Attribute di class = semua action; attribute di method = action itu saja |

---

## 2. KemenkeuSieve

### Apa itu?

`[KemenkeuSieve]` adalah attribute **post-processing** yang diletakkan pada **DTO class** (bukan controller). Setelah action selesai, sebelum response dikirim ke client, `KemenkeuSieveFilter` akan:

1. Memanggil `POST /iam-agent/sieve` ke IAM server
2. IAM server mengembalikan daftar field yang harus disembunyikan untuk user ini
3. Field tersebut di-set menjadi `null` di JSON response
4. Karena `JsonIgnoreCondition.WhenWritingNull` aktif, field yang `null` tidak muncul sama sekali

**Contoh**: User tanpa akses ke gaji akan mendapat response tanpa field `gajiBersih` dan `rekeningBank`.

### Penggunaan

**Step 1 — Beri `[KemenkeuSieve]` pada DTO class:**

```csharp
using Iam.Plugin.Attributes;

[KemenkeuSieve]  // ← Tandai DTO ini perlu di-sieve
public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Category { get; set; }

    // Field ini bisa di-redact oleh IAM berdasarkan permission user
    public decimal? HargaPokok { get; set; }
    public string? Supplier { get; set; }
}
```

**Step 2 — Tidak perlu perubahan di controller.** Filter berjalan otomatis:

```csharp
[ApiController]
[KemenkeuAuthorize]
[Route("[controller]")]
public class ProductController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetAll()
    {
        var result = await _productService.GetAllAsync();
        return Ok(result); // ← Filter berjalan otomatis sebelum response dikirim
    }
}
```

### Sieve Bekerja Otomatis untuk Semua Tipe Response

`KemenkeuSieveFilter` cerdas dalam mendeteksi apakah sieve perlu dijalankan:

| Tipe Response | Contoh | Diproses? |
|--------------|--------|-----------|
| Objek langsung | `ProductDto` | ✅ Ya |
| List objek | `List<ProductDto>` | ✅ Ya |
| Wrapper dengan list | `ApiResponse<List<ProductDto>>` | ✅ Ya (scan property) |
| Wrapper dengan objek | `ApiResponse<ProductDto>` | ✅ Ya (scan property) |
| DTO tanpa `[KemenkeuSieve]` | `CustomerSimpleDto` | ❌ Skip (no IAM call) |

### Mendefinisikan Field Redaction di IAM

Di IAM admin, definisikan field mana yang di-redact per policy. Contoh konfigurasi di IAM database:

```sql
-- Policy yang meredact field gaji
INSERT INTO Policies (Name, MatchingExpression, RequiredFields) VALUES (
    'Lihat Produk Tanpa Harga Pokok',
    'product.*',                           -- Cocok untuk semua endpoint product
    'HargaPokok,Supplier'                  -- Field yang di-null-kan
);
```

> **Catatan:** Konfigurasi sieve dikelola sepenuhnya di IAM server/database. Developer API cukup menambahkan `[KemenkeuSieve]` pada DTO.

### Contoh Nyata di `starter.api`

```csharp
// DTOs/ProductDto.cs

[KemenkeuSieve]  // ← Ditandai untuk di-sieve
public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string? Category { get; set; }  // Bisa di-redact
    public string Sku { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

Response untuk user dengan permission penuh:
```json
{
  "data": {
    "id": "...",
    "name": "Laptop",
    "price": 15000000,
    "category": "Electronics",
    "sku": "LAP-001"
  }
}
```

Response untuk user yang di-redact field `category`:
```json
{
  "data": {
    "id": "...",
    "name": "Laptop",
    "price": 15000000,
    "sku": "LAP-001"
    // field "category" tidak muncul
  }
}
```

### Sieve pada Nested Objects

Filter bekerja rekursif hingga kedalaman 5 level:

```csharp
[KemenkeuSieve]
public class OrderDto
{
    public Guid Id { get; set; }
    public List<OrderItemDto> Items { get; set; } = [];  // ← Nested list diproses juga
}

[KemenkeuSieve]
public class OrderItemDto
{
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }     // Bisa di-redact
    public decimal Discount { get; set; }      // Bisa di-redact
}
```

Field path untuk nested: `Items.UnitPrice`, `Items.Discount`

### Troubleshooting KemenkeuSieve

| Masalah | Penyebab | Solusi |
|---------|----------|--------|
| Field tidak ter-redact | DTO tidak ada `[KemenkeuSieve]` | Tambahkan attribute ke DTO class |
| Field masih muncul (null) | Serializer tidak ignore null | Pastikan `AddKemenkeuIam()` dipanggil (sudah set `WhenWritingNull`) |
| Sieve tidak berjalan di endpoint tertentu | Endpoint di bawah `/iam-agent/*` | Ini by-design untuk mencegah infinite loop |
| Semua field di-redact | Policy terlalu broad | Periksa konfigurasi `MatchingExpression` di IAM |

---

## 3. KemenkeuScope

### Apa itu?

`[KemenkeuScope]` adalah attribute **pre-processing** yang diletakkan pada **property DTO/entity** untuk menandai bahwa property tersebut merepresentasikan dimensi akses data (misal: kategori produk, kode satker, kode unit).

Berbeda dengan Sieve (yang menyembunyikan field di response), Scope **memfilter baris data di level SQL query** — sehingga hanya baris yang diizinkan yang di-fetch dari database.

```
Tanpa Scope:  SELECT * FROM products          → 1000 baris
Dengan Scope: SELECT * FROM products          → 50 baris
              WHERE category IN ('Electronics')
```

### Konsep Scope Types

Scope type didefinisikan di IAM dan umumnya merepresentasikan hierarki organisasi atau kategori data:

| Scope Type | Contoh Nilai | Keterangan |
|-----------|-------------|-----------|
| `KdDept` | `"015"`, `"020"` | Kode Departemen |
| `KdUnit` | `"3500"`, `"3510"` | Kode Unit Eselon II |
| `KdSatker` | `"455422"`, `"455300"` | Kode Satuan Kerja |
| `KdLokasi` | `"DKI"`, `"JB"` | Kode Lokasi/Provinsi |
| `Category` | `"Electronics"`, `"Books"` | Contoh custom scope |

Scope `["*"]` berarti user memiliki akses ke **semua nilai** untuk scope type tersebut.

### Penggunaan

**Step 1 — Beri `[KemenkeuScope]` pada property entity/DTO:**

```csharp
using Iam.Plugin.Attributes;

// Entity (Model) — tandai kolom yang menjadi filter scope
public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    [KemenkeuScope(ScopeType = "Category")]  // ← Ini adalah scope field
    public string? Category { get; set; }
}

// DTO — jika ApplyScope() dipanggil pada projected DTO
public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    [KemenkeuScope(ScopeType = "Category")]
    public string? Category { get; set; }
}
```

**Step 2 — Inject `IKemenkeuScopeContext` di service:**

```csharp
public class ProductService : IProductService
{
    private readonly ApplicationDbContext _context;
    private readonly IKemenkeuScopeContext _scopeContext;

    public ProductService(
        ApplicationDbContext context,
        IKemenkeuScopeContext scopeContext)  // ← Inject scope context
    {
        _context = context;
        _scopeContext = scopeContext;
    }
```

**Step 3 — Panggil `.ApplyScope(scopes)` pada query:**

```csharp
public async Task<ApiResponse<List<ProductDto>>> GetAllAsync()
{
    // Ambil scope user (di-cache per request)
    var scopes = await _scopeContext.GetScopesAsync();

    var products = await _context.Products
        .Where(p => !p.IsDeleted)
        .Select(p => new ProductDto
        {
            Id       = p.Id,
            Name     = p.Name,
            Price    = p.Price,
            Category = p.Category,  // ← Property ini punya [KemenkeuScope]
        })
        .ApplyScope(scopes)   // ← Tambahkan WHERE berdasarkan scope user
        .OrderByDescending(p => p.CreatedAt)
        .ToListAsync();

    return ApiResponse<List<ProductDto>>.SuccessResponse(products);
}
```

### Aturan Filter Scope

| Kondisi Scope User | SQL yang Dihasilkan | Hasil |
|-------------------|---------------------|-------|
| `Category: ["*"]` | *(tidak ada filter)* | Semua produk |
| `Category: ["Electronics", "Books"]` | `WHERE category IN ('Electronics', 'Books')` | Hanya produk kategori itu |
| `Category: []` atau tidak ada | `WHERE 1=0` | **Tidak ada data** (deny by default) |

### Operator Scope

Selain `Equals` (IN), scope mendukung dua operator lain:

| Operator | SQL yang Dihasilkan | Contoh Use Case |
|----------|---------------------|----------------|
| `Equals` | `WHERE col IN (...)` | Kode exact (kd_satker, category) |
| `StartsWith` | `WHERE col LIKE 'val%'` | Kode hierarkis (kd_unit dimulai '35') |
| `Contains` | `WHERE col LIKE '%val%'` | Pencarian substring |

Operator ditentukan oleh konfigurasi User Group di IAM, bukan di code.

### Multiple Scope Types

Jika entity memiliki lebih dari satu scope field, semua di-AND:

```csharp
public class AnggaranDto
{
    [KemenkeuScope(ScopeType = "KdUnit")]
    public string KdUnit { get; set; } = string.Empty;

    [KemenkeuScope(ScopeType = "KdSatker")]
    public string KdSatker { get; set; } = string.Empty;

    public string Uraian { get; set; } = string.Empty;
    public decimal Pagu { get; set; }
}
```

SQL yang dihasilkan:
```sql
WHERE kd_unit IN ('3500', '3510')
  AND kd_satker IN ('455422')
```

### Menggunakan Scope pada Pagination

`.ApplyScope()` kompatibel penuh dengan `Skip()`, `Take()`, dan `CountAsync()`:

```csharp
public async Task<ApiResponse<PagedApiResponse<ProductDto>>> GetPagedAsync(int page, int pageSize)
{
    var scopes = await _scopeContext.GetScopesAsync();

    // Buat base query dengan scope filter
    var baseQuery = _context.Products
        .Where(p => !p.IsDeleted)
        .Select(p => new ProductDto { ... })
        .ApplyScope(scopes);  // ← Filter diaplikasikan di sini

    // Count berdasarkan data yang sudah difilter
    var totalCount = await baseQuery.CountAsync();

    // Pagination pada data terfilter
    var products = await baseQuery
        .OrderByDescending(p => p.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return ApiResponse<PagedApiResponse<ProductDto>>.SuccessResponse(
        PagedApiResponse<ProductDto>.SuccessResponse(products, page, pageSize, totalCount));
}
```

> **Penting:** Karena filter ada di level SQL, `totalCount` sudah mencerminkan data yang diizinkan — pagination tetap akurat.

### Mengambil Scope Secara Manual

Jika perlu logika custom berdasarkan scope (bukan hanya filter sederhana):

```csharp
public class ReportService
{
    private readonly IKemenkeuIamService _iamService;

    public ReportService(IKemenkeuIamService iamService)
    {
        _iamService = iamService;
    }

    public async Task<ReportDto> GenerateReport(CancellationToken ct)
    {
        // Ambil scope langsung dari IAM service
        var scopes = await _iamService.GetUserScopes(ct);
        // scopes = { "Category": ["Electronics", "Books"], "KdSatker": ["*"] }

        // Akses manual
        if (scopes.TryGetValue("Category", out var categoryEntries))
        {
            var isWildcard = categoryEntries.Any(e => e.Value == "*");
            var allowedCategories = categoryEntries
                .Where(e => e.Value != "*")
                .Select(e => e.Value)
                .ToList();

            // Gunakan untuk logika custom...
        }
    }
}
```

### Contoh Nyata di `starter.api`

```csharp
// Models/Product.cs — Entity dengan scope field
public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    [KemenkeuScope(ScopeType = "Category")]  // ← Scope field
    public string? Category { get; set; }
    
    // ... field lainnya
}

// DTOs/ProductDto.cs — DTO dengan scope + sieve
[KemenkeuSieve]  // ← Untuk post-processing redaction
public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    [KemenkeuScope(ScopeType = "Category")]  // ← Untuk pre-processing scope filter
    public string? Category { get; set; }
}

// Services/ProductService.cs — Penggunaan scope di query
public async Task<ApiResponse<List<ProductDto>>> GetAllAsync()
{
    var scopes = await _scopeContext.GetScopesAsync();

    var products = await _context.Products
        .Where(p => !p.IsDeleted)
        .Select(p => new ProductDto
        {
            Id       = p.Id,
            Name     = p.Name,
            Price    = p.Price,
            Category = p.Category,
        })
        .ApplyScope(scopes)  // → SQL: WHERE category IN ('Electronics')
        .OrderByDescending(p => p.CreatedAt)
        .ToListAsync();

    return ApiResponse<List<ProductDto>>.SuccessResponse(products);
}
```

### Mendefinisikan Scope User di IAM

Scope diassign ke user melalui **User Group** di IAM database:

```sql
-- 1. Buat user group dengan scope
INSERT INTO UserGroups (Name, ScopeType, ScopeValues) VALUES (
    'Tim Elektronik',
    'Category',
    '["Electronics", "Computers"]'
);

-- 2. Assign user ke group
INSERT INTO UserGroupMember (UserId, GroupId) VALUES (@userId, @groupId);
```

Hasilnya: user tersebut hanya bisa melihat produk dengan `Category = 'Electronics'` atau `'Computers'`.

### Troubleshooting KemenkeuScope

| Masalah | Penyebab | Solusi |
|---------|----------|--------|
| Semua data tidak muncul | User tidak memiliki scope type yang diminta | Assign user ke User Group yang memiliki scope tersebut di IAM |
| Filter tidak bekerja | `[KemenkeuScope]` tidak ada pada property | Tambahkan attribute ke property entity/DTO |
| Filter tidak bekerja | `.ApplyScope()` tidak dipanggil | Pastikan `_scopeContext.GetScopesAsync()` dan `.ApplyScope(scopes)` dipanggil di service |
| `ApplyScope()` tidak dikenali | Namespace belum di-import | Tambahkan `using Iam.Plugin.Services;` |
| Pagination count salah | `CountAsync()` dipanggil sebelum `.ApplyScope()` | Panggil `.ApplyScope()` sebelum `CountAsync()` |

---

## Kombinasi Ketiganya

Penggunaan ideal adalah mengkombinasikan ketiga fitur ini:

```csharp
// DTO: KemenkeuSieve (post-processing) + KemenkeuScope (pre-processing)
[KemenkeuSieve]
public class AnggaranDto
{
    public Guid Id { get; set; }
    public string Uraian { get; set; } = string.Empty;
    public decimal Pagu { get; set; }

    [KemenkeuScope(ScopeType = "KdSatker")]  // Filter baris berdasarkan satker
    public string KdSatker { get; set; } = string.Empty;

    public decimal? RealisasiRahasia { get; set; }  // Bisa di-redact via Sieve
}

// Controller: KemenkeuAuthorize (proteksi akses)
[ApiController]
[KemenkeuAuthorize]
[Route("[controller]")]
public class AnggaranController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<AnggaranDto>>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpDelete("{id}/hard")]
    [KemenkeuAuthorize("anggaran:data:hard-delete")]  // Permission tambahan
    public async Task<IActionResult> HardDelete(Guid id) { ... }
}

// Service: ApplyScope untuk pre-processing
public async Task<ApiResponse<List<AnggaranDto>>> GetAllAsync()
{
    var scopes = await _scopeContext.GetScopesAsync();

    var data = await _db.Anggaran
        .Where(a => !a.IsDeleted)
        .Select(a => new AnggaranDto
        {
            Id                = a.Id,
            Uraian            = a.Uraian,
            Pagu              = a.Pagu,
            KdSatker          = a.KdSatker,
            RealisasiRahasia  = a.Realisasi,
        })
        .ApplyScope(scopes)  // Pre: SQL WHERE kd_satker IN (...)
        .ToListAsync();
        // Post: KemenkeuSieveFilter akan null-kan RealisasiRahasia jika user tidak punya akses

    return ApiResponse<List<AnggaranDto>>.SuccessResponse(data);
}
```

### Ringkasan Perbedaan

| Fitur | Attribute | Lokasi | Waktu | Cara Kerja |
|-------|-----------|--------|-------|-----------|
| **KemenkeuAuthorize** | `[KemenkeuAuthorize]` | Controller / Action | Pre-request | Cek akses endpoint ke IAM → 403 jika tidak boleh |
| **KemenkeuSieve** | `[KemenkeuSieve]` | DTO Class | Post-action | Null-kan field di response JSON |
| **KemenkeuScope** | `[KemenkeuScope]` | DTO/Entity Property | Di dalam service | Tambahkan WHERE clause ke SQL query |

---

## Referensi

- [iam.plugin/README.md](../../iam.plugin/README.md) — Dokumentasi plugin lengkap
- [iam.plugin/Attributes/](../../iam.plugin/Attributes/) — Source code attributes
- [iam.plugin/Services/QueryableScopeExtensions.cs](../../iam.plugin/Services/QueryableScopeExtensions.cs) — Implementasi `.ApplyScope()`
- [Controllers/ProductController.cs](../Controllers/ProductController.cs) — Contoh penggunaan `KemenkeuAuthorize`
- [DTOs/ProductDto.cs](../DTOs/ProductDto.cs) — Contoh penggunaan `KemenkeuSieve` + `KemenkeuScope`
- [Services/ProductService.cs](../Services/ProductService.cs) — Contoh penggunaan `.ApplyScope()`
